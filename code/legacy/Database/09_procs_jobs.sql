USE RentalTrack
GO
CREATE PROCEDURE job_RollBusinessDate
AS
SET NOCOUNT ON
DECLARE @d datetime
SET @d = DATEADD(day, 1, dbo.fnBizDate())
UPDATE AppSettings SET SettingValue = CONVERT(varchar(10), @d, 120) WHERE SettingKey = 'BusinessDate'
INSERT INTO JobLog (JobName, RunDate, Msg) VALUES ('RollBusinessDate', @d, 'Business date is now ' + CONVERT(varchar(10), @d, 120))
GO
CREATE PROCEDURE job_HoldPastDue
AS
SET NOCOUNT ON
DECLARE @days int, @cnt int
SELECT @days = CONVERT(int, SettingValue) FROM AppSettings WHERE SettingKey = 'HoldAfterDays'
UPDATE Customers SET StatusCd = 'H'
WHERE StatusCd = 'A' AND CustomerID IN
    (SELECT CustomerID FROM Invoices WHERE StatusCd = 'O' AND DATEDIFF(day, DueDate, dbo.fnBizDate()) > @days)
SET @cnt = @@ROWCOUNT
INSERT INTO JobLog (JobName, RunDate, Msg) VALUES ('HoldPastDue', dbo.fnBizDate(), CONVERT(varchar(10), @cnt) + ' customers put on hold')
GO
CREATE PROCEDURE job_StockCheck
AS
SET NOCOUNT ON
INSERT INTO JobLog (JobName, RunDate, Msg)
SELECT 'StockCheck', dbo.fnBizDate(), e.EquipCode + ' at branch ' + CONVERT(varchar(5), s.BranchID) + ' shows '
       + CONVERT(varchar(10), s.QtyOnHand) + ', expected ' + CONVERT(varchar(10), s.QtyOwned - ISNULL(o.QtyOut, 0) - ISNULL(m.QtyShop, 0))
FROM InventoryStock s
INNER JOIN Equipment e ON e.EquipmentID = s.EquipmentID
LEFT JOIN (SELECT i.EquipmentID, r.BranchID, SUM(i.Qty - i.ReturnedQty) AS QtyOut
           FROM RentalItems i INNER JOIN Rentals r ON r.RentalID = i.RentalID
           GROUP BY i.EquipmentID, r.BranchID) o ON o.EquipmentID = s.EquipmentID AND o.BranchID = s.BranchID
LEFT JOIN (SELECT EquipmentID, BranchID, SUM(Qty) AS QtyShop FROM MaintenanceOrders WHERE StatusCd = 'O'
           GROUP BY EquipmentID, BranchID) m ON m.EquipmentID = s.EquipmentID AND m.BranchID = s.BranchID
WHERE s.QtyOnHand <> s.QtyOwned - ISNULL(o.QtyOut, 0) - ISNULL(m.QtyShop, 0)
GO
CREATE PROCEDURE job_PurgeLogs
AS
SET NOCOUNT ON
DECLARE @cut datetime
SET @cut = DATEADD(year, -2, dbo.fnBizDate())
DELETE FROM InventoryLog WHERE LogDate < @cut
DELETE FROM JobLog WHERE RunDate < @cut
INSERT INTO JobLog (JobName, RunDate, Msg) VALUES ('PurgeLogs', dbo.fnBizDate(), 'Purged entries before ' + CONVERT(varchar(10), @cut, 120))
GO
