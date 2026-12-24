USE RentalTrack
GO
CREATE PROCEDURE usp_Equip_List
    @CategoryID int = 0, @Search varchar(50) = NULL, @ShowInactive bit = 0
AS
SET NOCOUNT ON
SELECT e.EquipmentID, e.EquipCode, e.Descr, c.CatName, e.DailyRate, e.WeeklyRate, e.ReplacementValue, e.IsActive,
       ISNULL(SUM(s.QtyOwned), 0) AS Owned, ISNULL(SUM(s.QtyOnHand), 0) AS OnHand
FROM Equipment e
INNER JOIN EquipmentCategories c ON c.CategoryID = e.CategoryID
LEFT JOIN InventoryStock s ON s.EquipmentID = e.EquipmentID
WHERE (@CategoryID = 0 OR e.CategoryID = @CategoryID)
  AND (@Search IS NULL OR e.Descr LIKE '%' + @Search + '%' OR e.EquipCode LIKE @Search + '%')
  AND (@ShowInactive = 1 OR e.IsActive = 1)
GROUP BY e.EquipmentID, e.EquipCode, e.Descr, c.CatName, e.DailyRate, e.WeeklyRate, e.ReplacementValue, e.IsActive
ORDER BY c.CatName, e.Descr
GO
CREATE PROCEDURE usp_Equip_ListForRental
    @BranchID int, @CategoryID int = 0
AS
SET NOCOUNT ON
SELECT e.EquipmentID, e.EquipCode, e.Descr, e.DailyRate, e.WeeklyRate, s.QtyOnHand
FROM Equipment e
INNER JOIN InventoryStock s ON s.EquipmentID = e.EquipmentID AND s.BranchID = @BranchID
WHERE e.IsActive = 1 AND (@CategoryID = 0 OR e.CategoryID = @CategoryID)
ORDER BY e.Descr
GO
CREATE PROCEDURE usp_Equip_Get
    @EquipmentID int
AS
SELECT * FROM Equipment WHERE EquipmentID = @EquipmentID
GO
CREATE PROCEDURE usp_Equip_Insert
    @EquipCode varchar(15), @Descr varchar(80), @CategoryID int,
    @DailyRate money, @WeeklyRate money, @ReplacementValue money
AS
SET NOCOUNT ON
INSERT INTO Equipment (EquipCode, Descr, CategoryID, DailyRate, WeeklyRate, ReplacementValue, IsActive, DateAdded)
VALUES (@EquipCode, @Descr, @CategoryID, @DailyRate, @WeeklyRate, @ReplacementValue, 1, dbo.fnBizDate())
SELECT SCOPE_IDENTITY() AS EquipmentID
GO
CREATE PROCEDURE usp_Equip_Update
    @EquipmentID int, @EquipCode varchar(15), @Descr varchar(80), @CategoryID int,
    @DailyRate money, @WeeklyRate money, @ReplacementValue money
AS
UPDATE Equipment SET EquipCode = @EquipCode, Descr = @Descr, CategoryID = @CategoryID,
    DailyRate = @DailyRate, WeeklyRate = @WeeklyRate, ReplacementValue = @ReplacementValue
WHERE EquipmentID = @EquipmentID
GO
CREATE PROCEDURE usp_Equip_Deactivate
    @EquipmentID int
AS
SET NOCOUNT ON
IF EXISTS (SELECT * FROM RentalItems i INNER JOIN Rentals r ON r.RentalID = i.RentalID
           WHERE i.EquipmentID = @EquipmentID AND r.StatusCd = 'O')
    SELECT 0 AS Ok
ELSE
BEGIN
    UPDATE Equipment SET IsActive = 0 WHERE EquipmentID = @EquipmentID
    SELECT 1 AS Ok
END
GO
CREATE PROCEDURE usp_Category_List
AS
SELECT CategoryID, CatName, DefDailyRate, DefWeeklyRate, LateFeePct FROM EquipmentCategories ORDER BY CatName
GO
CREATE PROCEDURE usp_Category_Get
    @CategoryID int
AS
SELECT * FROM EquipmentCategories WHERE CategoryID = @CategoryID
GO
CREATE PROCEDURE usp_Category_Save
    @CategoryID int, @CatName varchar(50), @DefDailyRate money, @DefWeeklyRate money, @LateFeePct decimal(5,4)
AS
IF @CategoryID = 0
    INSERT INTO EquipmentCategories (CatName, DefDailyRate, DefWeeklyRate, LateFeePct)
    VALUES (@CatName, @DefDailyRate, @DefWeeklyRate, @LateFeePct)
ELSE
    UPDATE EquipmentCategories SET CatName = @CatName, DefDailyRate = @DefDailyRate,
        DefWeeklyRate = @DefWeeklyRate, LateFeePct = @LateFeePct
    WHERE CategoryID = @CategoryID
GO
CREATE PROCEDURE usp_Category_Delete
    @CategoryID int
AS
SET NOCOUNT ON
IF EXISTS (SELECT * FROM Equipment WHERE CategoryID = @CategoryID)
    SELECT 0 AS Ok
ELSE
BEGIN
    DELETE FROM EquipmentCategories WHERE CategoryID = @CategoryID
    SELECT 1 AS Ok
END
GO
CREATE PROCEDURE usp_Category_ApplyRates
    @CategoryID int
AS
UPDATE e SET e.DailyRate = c.DefDailyRate, e.WeeklyRate = c.DefWeeklyRate
FROM Equipment e INNER JOIN EquipmentCategories c ON c.CategoryID = e.CategoryID
WHERE e.CategoryID = @CategoryID AND e.IsActive = 1
GO
CREATE PROCEDURE usp_Stock_GetByEquip
    @EquipmentID int
AS
SELECT s.EquipmentID, s.BranchID, b.BranchName, s.QtyOwned, s.QtyOnHand
FROM InventoryStock s INNER JOIN Branches b ON b.BranchID = s.BranchID
WHERE s.EquipmentID = @EquipmentID ORDER BY b.BranchName
GO
CREATE PROCEDURE usp_Stock_InitBranch
    @EquipmentID int, @BranchID int, @Qty int
AS
SET NOCOUNT ON
INSERT INTO InventoryStock (EquipmentID, BranchID, QtyOwned, QtyOnHand) VALUES (@EquipmentID, @BranchID, @Qty, @Qty)
GO
CREATE PROCEDURE usp_Stock_Adjust
    @EquipmentID int, @BranchID int, @QtyChange int, @Reason varchar(100)
AS
SET NOCOUNT ON
UPDATE InventoryStock SET QtyOwned = QtyOwned + @QtyChange, QtyOnHand = QtyOnHand + @QtyChange
WHERE EquipmentID = @EquipmentID AND BranchID = @BranchID
INSERT INTO InventoryLog (EquipmentID, BranchID, QtyChange, Reason, LogDate)
VALUES (@EquipmentID, @BranchID, @QtyChange, @Reason, dbo.fnBizDate())
GO
CREATE PROCEDURE usp_Stock_Transfer
    @EquipmentID int, @FromBranch int, @ToBranch int, @Qty int
AS
SET NOCOUNT ON
BEGIN TRAN
UPDATE InventoryStock SET QtyOwned = QtyOwned - @Qty, QtyOnHand = QtyOnHand - @Qty
WHERE EquipmentID = @EquipmentID AND BranchID = @FromBranch
UPDATE InventoryStock SET QtyOwned = QtyOwned + @Qty, QtyOnHand = QtyOnHand + @Qty
WHERE EquipmentID = @EquipmentID AND BranchID = @ToBranch
INSERT INTO InventoryLog (EquipmentID, BranchID, QtyChange, Reason, LogDate) VALUES (@EquipmentID, @FromBranch, 0 - @Qty, 'Transfer out', dbo.fnBizDate())
INSERT INTO InventoryLog (EquipmentID, BranchID, QtyChange, Reason, LogDate) VALUES (@EquipmentID, @ToBranch, @Qty, 'Transfer in', dbo.fnBizDate())
COMMIT
GO
CREATE PROCEDURE usp_InvLog_List
    @EquipmentID int
AS
SELECT TOP 30 l.LogDate, b.BranchName, l.QtyChange, l.Reason, r.RentalNo
FROM InventoryLog l INNER JOIN Branches b ON b.BranchID = l.BranchID
LEFT JOIN Rentals r ON r.RentalID = l.RentalID
WHERE l.EquipmentID = @EquipmentID ORDER BY l.LogID DESC
GO
CREATE PROCEDURE usp_Maint_List
    @StatusCd char(1) = 'O'
AS
SELECT m.*, e.EquipCode, e.Descr AS EquipDescr, b.BranchName
FROM MaintenanceOrders m
INNER JOIN Equipment e ON e.EquipmentID = m.EquipmentID
INNER JOIN Branches b ON b.BranchID = m.BranchID
WHERE m.StatusCd = @StatusCd ORDER BY m.OpenDate DESC, m.MaintID DESC
GO
CREATE PROCEDURE usp_Maint_Get
    @MaintID int
AS
SELECT m.*, e.Descr AS EquipDescr FROM MaintenanceOrders m INNER JOIN Equipment e ON e.EquipmentID = m.EquipmentID
WHERE m.MaintID = @MaintID
GO
CREATE PROCEDURE usp_Maint_Open
    @EquipmentID int, @BranchID int, @Qty int, @Descr varchar(200)
AS
SET NOCOUNT ON
INSERT INTO MaintenanceOrders (EquipmentID, BranchID, Qty, OpenDate, Descr) VALUES (@EquipmentID, @BranchID, @Qty, dbo.fnBizDate(), @Descr)
UPDATE InventoryStock SET QtyOnHand = QtyOnHand - @Qty WHERE EquipmentID = @EquipmentID AND BranchID = @BranchID
INSERT INTO InventoryLog (EquipmentID, BranchID, QtyChange, Reason, LogDate) VALUES (@EquipmentID, @BranchID, 0 - @Qty, 'To shop', dbo.fnBizDate())
GO
CREATE PROCEDURE usp_Maint_Close
    @MaintID int, @Cost money
AS
SET NOCOUNT ON
DECLARE @e int, @b int, @q int
SELECT @e = EquipmentID, @b = BranchID, @q = Qty FROM MaintenanceOrders WHERE MaintID = @MaintID AND StatusCd = 'O'
IF @e IS NULL RETURN
UPDATE MaintenanceOrders SET StatusCd = 'C', CloseDate = dbo.fnBizDate(), Cost = @Cost WHERE MaintID = @MaintID
UPDATE InventoryStock SET QtyOnHand = QtyOnHand + @q WHERE EquipmentID = @e AND BranchID = @b
INSERT INTO InventoryLog (EquipmentID, BranchID, QtyChange, Reason, LogDate) VALUES (@e, @b, @q, 'From shop', dbo.fnBizDate())
GO
CREATE PROCEDURE usp_Maint_HistoryByEquip
    @EquipmentID int
AS
SELECT MaintID, OpenDate, CloseDate, Descr, Cost, StatusCd FROM MaintenanceOrders WHERE EquipmentID = @EquipmentID ORDER BY MaintID DESC
GO
CREATE PROCEDURE usp_Equip_Reactivate
    @EquipmentID int
AS
UPDATE Equipment SET IsActive = 1 WHERE EquipmentID = @EquipmentID
GO
