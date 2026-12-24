USE RentalTrack
GO
CREATE PROCEDURE usp_Dash_Counts
    @BranchID int
AS
SET NOCOUNT ON
DECLARE @today datetime
SET @today = dbo.fnBizDate()
SELECT
 (SELECT COUNT(*) FROM Rentals WITH (NOLOCK) WHERE StatusCd = 'O' AND (@BranchID = 0 OR BranchID = @BranchID)) AS OpenRentals,
 (SELECT COUNT(*) FROM Rentals WITH (NOLOCK) WHERE StatusCd = 'O' AND DueDate < @today AND (@BranchID = 0 OR BranchID = @BranchID)) AS Overdue,
 (SELECT COUNT(*) FROM Rentals WITH (NOLOCK) WHERE StatusCd = 'R' AND (@BranchID = 0 OR BranchID = @BranchID)) AS ToInvoice,
 (SELECT ISNULL(SUM(TotalAmt - AmtPaid), 0) FROM Invoices WITH (NOLOCK) WHERE StatusCd = 'O') AS OpenAR,
 (SELECT COUNT(*) FROM MaintenanceOrders WITH (NOLOCK) WHERE StatusCd = 'O' AND (@BranchID = 0 OR BranchID = @BranchID)) AS InShop
GO
CREATE PROCEDURE usp_Dash_RecentActivity
AS
SET NOCOUNT ON
SELECT TOP 10 * FROM (
    SELECT * FROM (SELECT TOP 10 CreatedDate AS ActDate, 'Rental ' + RentalNo + ' created' AS Msg, RentalID AS SortID FROM Rentals ORDER BY RentalID DESC) a
    UNION ALL
    SELECT * FROM (SELECT TOP 10 InvoiceDate AS ActDate, 'Invoice ' + InvoiceNo + ' created' AS Msg, InvoiceID AS SortID FROM Invoices ORDER BY InvoiceID DESC) b
) x ORDER BY ActDate DESC, SortID DESC, Msg
GO
CREATE PROCEDURE rpt_Overdue
    @BranchID int
AS
SET NOCOUNT ON
SELECT r.RentalID, r.RentalNo, c.CustName, c.Phone, b.BranchName, e.Descr, i.Qty - i.ReturnedQty AS QtyOut, r.DueDate,
       DATEDIFF(day, r.DueDate, dbo.fnBizDate()) AS DaysLate, i.DailyRate, ec.LateFeePct
FROM Rentals r WITH (NOLOCK)
INNER JOIN RentalItems i WITH (NOLOCK) ON i.RentalID = r.RentalID
INNER JOIN Customers c WITH (NOLOCK) ON c.CustomerID = r.CustomerID
INNER JOIN Branches b ON b.BranchID = r.BranchID
INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID
INNER JOIN EquipmentCategories ec ON ec.CategoryID = e.CategoryID
WHERE r.StatusCd = 'O' AND i.ReturnedQty < i.Qty AND r.DueDate < dbo.fnBizDate()
  AND (@BranchID = 0 OR r.BranchID = @BranchID)
ORDER BY r.DueDate, r.RentalNo, i.RentalItemID
GO
CREATE PROCEDURE rpt_Aging
    @AsOf datetime
AS
SET NOCOUNT ON
SELECT c.CustomerID, c.CustName,
    SUM(CASE WHEN DATEDIFF(day, i.DueDate, @AsOf) <= 0 THEN i.TotalAmt - i.AmtPaid ELSE 0 END) AS CurrentAmt,
    SUM(CASE WHEN DATEDIFF(day, i.DueDate, @AsOf) BETWEEN 1 AND 30 THEN i.TotalAmt - i.AmtPaid ELSE 0 END) AS D30,
    SUM(CASE WHEN DATEDIFF(day, i.DueDate, @AsOf) BETWEEN 31 AND 60 THEN i.TotalAmt - i.AmtPaid ELSE 0 END) AS D60,
    SUM(CASE WHEN DATEDIFF(day, i.DueDate, @AsOf) > 60 THEN i.TotalAmt - i.AmtPaid ELSE 0 END) AS D90,
    SUM(i.TotalAmt - i.AmtPaid) AS TotalDue
FROM Invoices i WITH (NOLOCK) INNER JOIN Customers c WITH (NOLOCK) ON c.CustomerID = i.CustomerID
WHERE i.StatusCd = 'O'
GROUP BY c.CustomerID, c.CustName
ORDER BY c.CustName
GO
CREATE PROCEDURE rpt_AgingDetail
    @CustomerID int, @AsOf datetime
AS
SELECT InvoiceID, InvoiceNo, InvoiceDate, DueDate, DATEDIFF(day, DueDate, @AsOf) AS DaysPast, TotalAmt - AmtPaid AS Balance
FROM Invoices WITH (NOLOCK) WHERE CustomerID = @CustomerID AND StatusCd = 'O' ORDER BY DueDate, InvoiceID
GO
CREATE PROCEDURE usp_Settings_List
AS
SELECT SettingKey, SettingValue FROM AppSettings ORDER BY SettingKey
GO
CREATE PROCEDURE usp_Setting_Save
    @SettingKey varchar(50), @SettingValue varchar(200)
AS
UPDATE AppSettings SET SettingValue = @SettingValue WHERE SettingKey = @SettingKey
GO
CREATE PROCEDURE usp_Branch_List
AS
SELECT BranchID, BranchName FROM Branches ORDER BY BranchID
GO
CREATE PROCEDURE usp_Employee_Login
    @EmpCode varchar(10)
AS
SELECT e.EmpID, e.EmpCode, e.FirstName, e.LastName, e.RoleCd, e.BranchID, b.BranchName
FROM Employees e INNER JOIN Branches b ON b.BranchID = e.BranchID
WHERE e.EmpCode = @EmpCode AND e.Active = 1
GO
CREATE PROCEDURE usp_Employee_List
AS
SELECT e.*, b.BranchName FROM Employees e INNER JOIN Branches b ON b.BranchID = e.BranchID ORDER BY e.LastName, e.FirstName
GO
CREATE PROCEDURE usp_Employee_Save
    @EmpID int, @EmpCode varchar(10), @FirstName varchar(40), @LastName varchar(40), @BranchID int, @RoleCd char(1), @Active bit
AS
IF @EmpID = 0
    INSERT INTO Employees (EmpCode, FirstName, LastName, BranchID, RoleCd, Active) VALUES (@EmpCode, @FirstName, @LastName, @BranchID, @RoleCd, @Active)
ELSE
    UPDATE Employees SET EmpCode = @EmpCode, FirstName = @FirstName, LastName = @LastName, BranchID = @BranchID, RoleCd = @RoleCd, Active = @Active
    WHERE EmpID = @EmpID
GO
