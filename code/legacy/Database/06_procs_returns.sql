USE RentalTrack
GO
CREATE PROCEDURE usp_Return_GetOpenItems
    @RentalID int
AS
SET NOCOUNT ON
SELECT i.RentalItemID, i.EquipmentID, e.EquipCode, e.Descr, i.Qty, i.ReturnedQty, i.Qty - i.ReturnedQty AS QtyOut,
       i.DailyRate, c.LateFeePct
FROM RentalItems i
INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID
INNER JOIN EquipmentCategories c ON c.CategoryID = e.CategoryID
WHERE i.RentalID = @RentalID AND i.ReturnedQty < i.Qty
ORDER BY i.RentalItemID
GO
CREATE PROCEDURE usp_Return_Item
    @RentalItemID int, @Qty int, @LateFee money
AS
SET NOCOUNT ON
UPDATE RentalItems SET ReturnedQty = ReturnedQty + @Qty, LateFee = LateFee + @LateFee
WHERE RentalItemID = @RentalItemID
GO
CREATE PROCEDURE usp_Return_Complete
    @RentalID int, @ReturnDate datetime
AS
SET NOCOUNT ON
UPDATE Rentals SET LateFee = (SELECT SUM(LateFee) FROM RentalItems WHERE RentalID = @RentalID)
WHERE RentalID = @RentalID
IF NOT EXISTS (SELECT * FROM RentalItems WHERE RentalID = @RentalID AND ReturnedQty < Qty)
BEGIN
    UPDATE Rentals SET ReturnDate = @ReturnDate WHERE RentalID = @RentalID
    EXEC usp_Rental_SetStatus @RentalID, 'R'
END
GO
CREATE PROCEDURE usp_LateFee_GetByRental
    @RentalID int
AS
SELECT e.Descr, i.ReturnedQty, i.LateFee FROM RentalItems i INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID
WHERE i.RentalID = @RentalID AND i.LateFee > 0
GO
CREATE PROCEDURE usp_LateFee_Waive
    @RentalID int, @EmpID int
AS
SET NOCOUNT ON
DECLARE @amt money, @cust int, @no varchar(10)
SELECT @amt = LateFee, @cust = CustomerID, @no = RentalNo FROM Rentals WHERE RentalID = @RentalID
UPDATE RentalItems SET LateFee = 0 WHERE RentalID = @RentalID
UPDATE Rentals SET LateFee = 0 WHERE RentalID = @RentalID
INSERT INTO CustomerNotes (CustomerID, NoteText, EnteredBy, EnteredDate)
VALUES (@cust, 'Late fee of ' + CONVERT(varchar(20), @amt) + ' waived on ' + @no, @EmpID, dbo.fnBizDate())
GO
CREATE PROCEDURE usp_DamageType_List
AS
SELECT DamageTypeID, DamageDesc, DefaultCost FROM DamageTypes ORDER BY DamageDesc
GO
CREATE PROCEDURE usp_Damage_UpdateRentalTotal
    @RentalID int
AS
SET NOCOUNT ON
UPDATE Rentals SET DamageTotal = ISNULL((SELECT SUM(ChargeAmt) FROM DamageCharges WHERE RentalID = @RentalID), 0)
WHERE RentalID = @RentalID
GO
CREATE PROCEDURE usp_Damage_Insert
    @RentalID int, @RentalItemID int, @DamageTypeID int,
    @RepairCost money, @ChargeAmt money, @Notes varchar(300), @EmpID int
AS
SET NOCOUNT ON
DECLARE @repl money
SELECT @repl = e.ReplacementValue FROM RentalItems i INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID
WHERE i.RentalItemID = @RentalItemID
IF @ChargeAmt > @repl SET @ChargeAmt = @repl
INSERT INTO DamageCharges (RentalID, RentalItemID, DamageTypeID, RepairCost, ChargeAmt, Notes, EnteredDate, EmpID)
VALUES (@RentalID, @RentalItemID, @DamageTypeID, @RepairCost, @ChargeAmt, @Notes, dbo.fnBizDate(), @EmpID)
EXEC usp_Damage_UpdateRentalTotal @RentalID
GO
CREATE PROCEDURE usp_Damage_ListByRental
    @RentalID int
AS
SELECT d.DamageID, d.RentalItemID, e.Descr, t.DamageDesc, d.RepairCost, d.ChargeAmt, d.Notes, d.EnteredDate
FROM DamageCharges d
INNER JOIN DamageTypes t ON t.DamageTypeID = d.DamageTypeID
INNER JOIN RentalItems i ON i.RentalItemID = d.RentalItemID
INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID
WHERE d.RentalID = @RentalID ORDER BY d.DamageID
GO
CREATE PROCEDURE usp_Damage_Delete
    @DamageID int
AS
SET NOCOUNT ON
DECLARE @r int
SELECT @r = RentalID FROM DamageCharges WHERE DamageID = @DamageID
DELETE FROM DamageCharges WHERE DamageID = @DamageID
EXEC usp_Damage_UpdateRentalTotal @r
GO
