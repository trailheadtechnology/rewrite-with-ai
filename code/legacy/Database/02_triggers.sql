USE RentalTrack
GO
CREATE TRIGGER trg_RentalItems_Stock ON RentalItems
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON
    DECLARE @ItemID int, @RentalID int, @EquipID int, @Qty int, @RetQty int
    DECLARE @OldRet int, @BranchID int, @Chg int

    SELECT @ItemID = RentalItemID, @RentalID = RentalID, @EquipID = EquipmentID,
           @Qty = Qty, @RetQty = ReturnedQty
    FROM inserted

    IF @ItemID IS NULL RETURN

    SELECT @BranchID = BranchID FROM Rentals WHERE RentalID = @RentalID

    IF NOT EXISTS (SELECT * FROM deleted)
        SET @Chg = 0 - @Qty
    ELSE
    BEGIN
        SELECT @OldRet = ReturnedQty FROM deleted WHERE RentalItemID = @ItemID
        SET @Chg = @RetQty - @OldRet
    END

    IF @Chg <> 0
    BEGIN
        UPDATE InventoryStock SET QtyOnHand = QtyOnHand + @Chg
        WHERE EquipmentID = @EquipID AND BranchID = @BranchID

        INSERT INTO InventoryLog (EquipmentID, BranchID, QtyChange, Reason, RentalID, LogDate)
        VALUES (@EquipID, @BranchID, @Chg, CASE WHEN @Chg < 0 THEN 'Rental out' ELSE 'Rental return' END, @RentalID, dbo.fnBizDate())
    END
END
GO
