USE RentalTrack
GO
CREATE PROCEDURE usp_Customer_Search
    @Name varchar(50) = NULL, @City varchar(50) = NULL, @StatusCd char(1) = NULL
AS
SET NOCOUNT ON
DECLARE @sql nvarchar(2000)
SET @sql = N'SELECT CustomerID, CustNo, CustName, City, State, Phone, StatusCd, CreditLimit FROM Customers WHERE 1=1'
IF ISNULL(@Name, '') <> '' SET @sql = @sql + N' AND CustName LIKE ''%'' + @Name + ''%'''
IF ISNULL(@City, '') <> '' SET @sql = @sql + N' AND City LIKE @City + ''%'''
IF ISNULL(@StatusCd, '') <> '' SET @sql = @sql + N' AND StatusCd = @StatusCd'
SET @sql = @sql + N' ORDER BY CustName'
EXEC sp_executesql @sql, N'@Name varchar(50), @City varchar(50), @StatusCd char(1)', @Name, @City, @StatusCd
GO
CREATE PROCEDURE usp_Customer_Get
    @CustomerID int
AS
SET NOCOUNT ON
SELECT * FROM Customers WHERE CustomerID = @CustomerID
GO
CREATE PROCEDURE usp_Customer_GetList
AS
SET NOCOUNT ON
SELECT CustomerID, CustName + ' (' + CustNo + ')' AS DisplayName FROM Customers ORDER BY CustName
GO
CREATE PROCEDURE usp_Customer_Insert
    @CustName varchar(80), @Addr1 varchar(100), @City varchar(50), @State char(2), @Zip varchar(10),
    @Phone varchar(20), @Email varchar(100), @CreditLimit money, @TaxExempt bit, @DiscountPct decimal(5,2)
AS
SET NOCOUNT ON
DECLARE @n int
EXEC GetNextNumber 'CUSTOMER', @n OUTPUT
INSERT INTO Customers (CustNo, CustName, Addr1, City, State, Zip, Phone, Email, CreditLimit, TaxExempt, DiscountPct, StatusCd, CreatedDate)
VALUES ('C' + CONVERT(varchar(8), @n), @CustName, @Addr1, @City, @State, @Zip, @Phone, @Email, @CreditLimit, @TaxExempt, @DiscountPct, 'A', dbo.fnBizDate())
SELECT SCOPE_IDENTITY() AS CustomerID
GO
CREATE PROCEDURE usp_Customer_Update
    @CustomerID int,
    @CustName varchar(80), @Addr1 varchar(100), @City varchar(50), @State char(2), @Zip varchar(10),
    @Phone varchar(20), @Email varchar(100), @CreditLimit money, @TaxExempt bit, @DiscountPct decimal(5,2)
AS
UPDATE Customers SET CustName = @CustName, Addr1 = @Addr1, City = @City, State = @State, Zip = @Zip,
    Phone = @Phone, Email = @Email, CreditLimit = @CreditLimit, TaxExempt = @TaxExempt, DiscountPct = @DiscountPct
WHERE CustomerID = @CustomerID
GO
CREATE PROCEDURE usp_Customer_SetHold
    @CustomerID int, @Hold bit
AS
UPDATE Customers SET StatusCd = CASE WHEN @Hold = 1 THEN 'H' ELSE 'A' END WHERE CustomerID = @CustomerID
GO
CREATE PROCEDURE usp_Cust_GetBalance
    @CustomerID int
AS
SET NOCOUNT ON
SELECT ISNULL(SUM(TotalAmt - AmtPaid), 0) AS Balance,
       ISNULL(SUM(CASE WHEN DueDate < dbo.fnBizDate() THEN TotalAmt - AmtPaid ELSE 0 END), 0) AS PastDue
FROM Invoices WHERE CustomerID = @CustomerID AND StatusCd = 'O'
GO
CREATE PROCEDURE usp_CustContact_List
    @CustomerID int
AS
SELECT * FROM CustomerContacts WHERE CustomerID = @CustomerID ORDER BY IsPrimary DESC, ContactName
GO
CREATE PROCEDURE usp_CustContact_Save
    @ContactID int, @CustomerID int, @ContactName varchar(80), @Phone varchar(20), @Email varchar(100), @IsPrimary bit
AS
SET NOCOUNT ON
IF @IsPrimary = 1
    UPDATE CustomerContacts SET IsPrimary = 0 WHERE CustomerID = @CustomerID
IF @ContactID = 0
    INSERT INTO CustomerContacts (CustomerID, ContactName, Phone, Email, IsPrimary)
    VALUES (@CustomerID, @ContactName, @Phone, @Email, @IsPrimary)
ELSE
    UPDATE CustomerContacts SET ContactName = @ContactName, Phone = @Phone, Email = @Email, IsPrimary = @IsPrimary
    WHERE ContactID = @ContactID
GO
CREATE PROCEDURE usp_CustContact_Delete
    @ContactID int
AS
DELETE FROM CustomerContacts WHERE ContactID = @ContactID
GO
CREATE PROCEDURE usp_CustNote_List
    @CustomerID int
AS
SELECT n.NoteID, n.NoteText, n.EnteredDate, e.EmpCode
FROM CustomerNotes n LEFT JOIN Employees e ON e.EmpID = n.EnteredBy
WHERE n.CustomerID = @CustomerID ORDER BY n.NoteID DESC
GO
CREATE PROCEDURE usp_CustNote_Add
    @CustomerID int, @NoteText varchar(1000), @EmpID int
AS
INSERT INTO CustomerNotes (CustomerID, NoteText, EnteredBy, EnteredDate) VALUES (@CustomerID, @NoteText, @EmpID, dbo.fnBizDate())
GO
