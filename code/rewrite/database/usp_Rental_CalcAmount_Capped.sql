-- Question 1: extra days never cost more than one week, so 13 days doesn't cost more than 14.
-- This is usp_Rental_CalcAmount from code/legacy/Database/03_procs_rentals.sql with that one change.
-- It has its own name because both apps use this database, and the old app has to keep the original.
-- For new rentals the same rule is RentalPrice.For in RentalTrack.Core.
USE RentalTrack
GO
CREATE OR ALTER PROCEDURE usp_Rental_CalcAmount_Capped
    @RentalID int
AS
SET NOCOUNT ON
DECLARE @days int, @wks int, @xtra int
SELECT @days = DATEDIFF(day, StartDate, DueDate) FROM Rentals WHERE RentalID = @RentalID
IF @days < 1 SET @days = 1
SET @wks = @days / 7
SET @xtra = @days % 7

UPDATE RentalItems
SET LineAmt = Qty * ((@wks * WeeklyRate) + CASE WHEN @xtra * DailyRate > WeeklyRate THEN WeeklyRate ELSE @xtra * DailyRate END)
WHERE RentalID = @RentalID

UPDATE Rentals SET RentalAmt = (SELECT SUM(LineAmt) FROM RentalItems WHERE RentalID = @RentalID)
WHERE RentalID = @RentalID
GO
