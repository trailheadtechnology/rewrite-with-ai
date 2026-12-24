USE RentalTrack
GO
CREATE TABLE AppSettings (
    SettingKey   varchar(50)  NOT NULL CONSTRAINT PK_AppSettings PRIMARY KEY,
    SettingValue varchar(200) NOT NULL
)
GO
CREATE TABLE NextNumbers (
    NumType varchar(20) NOT NULL CONSTRAINT PK_NextNumbers PRIMARY KEY,
    NextVal int NOT NULL
)
GO
CREATE TABLE JobLog (
    JobLogID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_JobLog PRIMARY KEY,
    JobName  varchar(50) NOT NULL,
    RunDate  datetime NOT NULL,
    Msg      varchar(500) NULL
)
GO
CREATE TABLE Branches (
    BranchID   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Branches PRIMARY KEY,
    BranchName varchar(50) NOT NULL,
    Address1   varchar(100) NULL,
    City       varchar(50) NULL,
    State      char(2) NULL,
    Phone      varchar(20) NULL
)
GO
CREATE TABLE Employees (
    EmpID     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Employees PRIMARY KEY,
    EmpCode   varchar(10) NOT NULL CONSTRAINT UQ_Employees_Code UNIQUE,
    FirstName varchar(40) NOT NULL,
    LastName  varchar(40) NOT NULL,
    BranchID  int NOT NULL CONSTRAINT FK_Emp_Branch REFERENCES Branches(BranchID),
    RoleCd    char(1) NOT NULL,   -- A admin, M manager, C counter
    Active    bit NOT NULL DEFAULT 1
)
GO
CREATE TABLE TaxRates (
    TaxRateID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaxRates PRIMARY KEY,
    StateCd   char(2) NOT NULL,
    RatePct   decimal(6,4) NOT NULL,
    EffDate   datetime NOT NULL
)
GO
CREATE TABLE EquipmentCategories (
    CategoryID    int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EquipmentCategories PRIMARY KEY,
    CatName       varchar(50) NOT NULL,
    DefDailyRate  money NOT NULL,
    DefWeeklyRate money NOT NULL,
    LateFeePct    decimal(5,4) NOT NULL
)
GO
CREATE TABLE Equipment (
    EquipmentID      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Equipment PRIMARY KEY,
    EquipCode        varchar(15) NOT NULL,
    Descr            varchar(80) NOT NULL,
    CategoryID       int NOT NULL CONSTRAINT FK_Equip_Cat REFERENCES EquipmentCategories(CategoryID),
    DailyRate        money NOT NULL,
    WeeklyRate       money NOT NULL,
    ReplacementValue money NOT NULL,
    IsActive         bit NOT NULL DEFAULT 1,
    DateAdded        datetime NULL
)
GO
CREATE TABLE InventoryStock (
    EquipmentID int NOT NULL CONSTRAINT FK_Stock_Equip REFERENCES Equipment(EquipmentID),
    BranchID    int NOT NULL CONSTRAINT FK_Stock_Branch REFERENCES Branches(BranchID),
    QtyOwned    int NOT NULL DEFAULT 0,
    QtyOnHand   int NOT NULL DEFAULT 0,
    CONSTRAINT PK_InventoryStock PRIMARY KEY (EquipmentID, BranchID)
)
GO
CREATE TABLE InventoryLog (
    LogID       int IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventoryLog PRIMARY KEY,
    EquipmentID int NOT NULL,
    BranchID    int NOT NULL,
    QtyChange   int NOT NULL,
    Reason      varchar(100) NULL,
    RentalID    int NULL,
    LogDate     datetime NOT NULL
)
GO
CREATE TABLE Customers (
    CustomerID  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
    CustNo      varchar(10) NOT NULL,
    CustName    varchar(80) NOT NULL,
    Addr1       varchar(100) NULL,
    City        varchar(50) NULL,
    State       char(2) NULL,
    Zip         varchar(10) NULL,
    Phone       varchar(20) NULL,
    Email       varchar(100) NULL,
    CreditLimit money NOT NULL DEFAULT 5000,
    TaxExempt   bit NOT NULL DEFAULT 0,
    DiscountPct decimal(5,2) NOT NULL DEFAULT 0,
    StatusCd    char(1) NOT NULL DEFAULT 'A',   -- A active, H hold
    CreatedDate datetime NULL
)
GO
CREATE TABLE CustomerContacts (
    ContactID   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomerContacts PRIMARY KEY,
    CustomerID  int NOT NULL CONSTRAINT FK_Contact_Cust REFERENCES Customers(CustomerID),
    ContactName varchar(80) NOT NULL,
    Phone       varchar(20) NULL,
    Email       varchar(100) NULL,
    IsPrimary   bit NOT NULL DEFAULT 0
)
GO
CREATE TABLE CustomerNotes (
    NoteID      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomerNotes PRIMARY KEY,
    CustomerID  int NOT NULL CONSTRAINT FK_Note_Cust REFERENCES Customers(CustomerID),
    NoteText    varchar(1000) NOT NULL,
    EnteredBy   int NULL,
    EnteredDate datetime NOT NULL
)
GO
CREATE TABLE RentalStatus (
    StatusCd   char(1) NOT NULL CONSTRAINT PK_RentalStatus PRIMARY KEY,
    StatusDesc varchar(20) NOT NULL
)
GO
CREATE TABLE Rentals (
    RentalID    int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Rentals PRIMARY KEY,
    RentalNo    varchar(10) NOT NULL,
    CustomerID  int NOT NULL CONSTRAINT FK_Rentals_Cust REFERENCES Customers(CustomerID),
    BranchID    int NOT NULL CONSTRAINT FK_Rentals_Branch REFERENCES Branches(BranchID),
    EmpID       int NOT NULL,
    StartDate   datetime NOT NULL,
    DueDate     datetime NOT NULL,
    ReturnDate  datetime NULL,
    StatusCd    char(1) NOT NULL CONSTRAINT FK_Rentals_Status REFERENCES RentalStatus(StatusCd),
    PONumber    varchar(30) NULL,
    Notes       varchar(500) NULL,
    RentalAmt   money NOT NULL DEFAULT 0,
    LateFee     money NOT NULL DEFAULT 0,
    DamageTotal money NOT NULL DEFAULT 0,
    CreatedDate datetime NULL
)
GO
CREATE INDEX IX_Rentals_Cust ON Rentals(CustomerID)
CREATE INDEX IX_Rentals_No ON Rentals(RentalNo)
GO
CREATE TABLE RentalItems (
    RentalItemID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_RentalItems PRIMARY KEY,
    RentalID     int NOT NULL CONSTRAINT FK_Items_Rental REFERENCES Rentals(RentalID),
    EquipmentID  int NOT NULL CONSTRAINT FK_Items_Equip REFERENCES Equipment(EquipmentID),
    Qty          int NOT NULL,
    DailyRate    money NOT NULL,
    WeeklyRate   money NOT NULL,
    LineAmt      money NOT NULL DEFAULT 0,
    LateFee      money NOT NULL DEFAULT 0,
    ReturnedQty  int NOT NULL DEFAULT 0
)
GO
CREATE INDEX IX_RentalItems_Rental ON RentalItems(RentalID)
GO
CREATE TABLE RentalExtensions (
    ExtID      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_RentalExtensions PRIMARY KEY,
    RentalID   int NOT NULL CONSTRAINT FK_Ext_Rental REFERENCES Rentals(RentalID),
    OldDueDate datetime NOT NULL,
    NewDueDate datetime NOT NULL,
    ExtDate    datetime NOT NULL,
    EmpID      int NULL,
    Reason     varchar(200) NULL
)
GO
CREATE TABLE DamageTypes (
    DamageTypeID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DamageTypes PRIMARY KEY,
    DamageDesc   varchar(50) NOT NULL,
    DefaultCost  money NOT NULL
)
GO
CREATE TABLE DamageCharges (
    DamageID     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DamageCharges PRIMARY KEY,
    RentalID     int NOT NULL CONSTRAINT FK_Dmg_Rental REFERENCES Rentals(RentalID),
    RentalItemID int NOT NULL CONSTRAINT FK_Dmg_Item REFERENCES RentalItems(RentalItemID),
    DamageTypeID int NOT NULL CONSTRAINT FK_Dmg_Type REFERENCES DamageTypes(DamageTypeID),
    RepairCost   money NOT NULL,
    ChargeAmt    money NOT NULL,
    Notes        varchar(300) NULL,
    EnteredDate  datetime NOT NULL,
    EmpID        int NULL
)
GO
CREATE TABLE Invoices (
    InvoiceID   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Invoices PRIMARY KEY,
    InvoiceNo   varchar(10) NOT NULL,
    RentalID    int NOT NULL CONSTRAINT FK_Inv_Rental REFERENCES Rentals(RentalID),
    CustomerID  int NOT NULL CONSTRAINT FK_Inv_Cust REFERENCES Customers(CustomerID),
    InvoiceDate datetime NOT NULL,
    DueDate     datetime NOT NULL,
    RentalAmt   money NOT NULL DEFAULT 0,
    LateFeeAmt  money NOT NULL DEFAULT 0,
    DamageAmt   money NOT NULL DEFAULT 0,
    DiscountAmt money NOT NULL DEFAULT 0,
    TaxAmt      money NOT NULL DEFAULT 0,
    TotalAmt    money NOT NULL DEFAULT 0,
    AmtPaid     money NOT NULL DEFAULT 0,
    StatusCd    char(1) NOT NULL DEFAULT 'O',   -- O open, P paid, V void
    PrintedDate datetime NULL,
    EmpID       int NULL
)
GO
CREATE INDEX IX_Invoices_Cust ON Invoices(CustomerID)
GO
CREATE TABLE InvoiceLines (
    InvoiceLineID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_InvoiceLines PRIMARY KEY,
    InvoiceID     int NOT NULL CONSTRAINT FK_Lines_Inv REFERENCES Invoices(InvoiceID),
    LineNum       int NOT NULL,
    LineType      char(1) NOT NULL,   -- R rental, L late, D damage
    Descr         varchar(150) NOT NULL,
    Qty           int NOT NULL DEFAULT 1,
    Amt           money NOT NULL
)
GO
CREATE INDEX IX_InvoiceLines_Inv ON InvoiceLines(InvoiceID)
GO
CREATE TABLE Payments (
    PaymentID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payments PRIMARY KEY,
    InvoiceID int NOT NULL CONSTRAINT FK_Pay_Inv REFERENCES Invoices(InvoiceID),
    PayDate   datetime NOT NULL,
    Amt       money NOT NULL,
    PayMethod varchar(20) NOT NULL,
    RefNo     varchar(30) NULL,
    EmpID     int NULL
)
GO
CREATE TABLE CreditMemos (
    CreditMemoID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CreditMemos PRIMARY KEY,
    CMNo         varchar(10) NOT NULL,
    InvoiceID    int NOT NULL CONSTRAINT FK_CM_Inv REFERENCES Invoices(InvoiceID),
    CustomerID   int NOT NULL,
    CMDate       datetime NOT NULL,
    Amt          money NOT NULL,
    Reason       varchar(200) NULL,
    EmpID        int NULL
)
GO
CREATE TABLE MaintenanceOrders (
    MaintID     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MaintenanceOrders PRIMARY KEY,
    EquipmentID int NOT NULL CONSTRAINT FK_Maint_Equip REFERENCES Equipment(EquipmentID),
    BranchID    int NOT NULL,
    Qty         int NOT NULL DEFAULT 1,
    OpenDate    datetime NOT NULL,
    CloseDate   datetime NULL,
    Descr       varchar(200) NULL,
    Cost        money NOT NULL DEFAULT 0,
    StatusCd    char(1) NOT NULL DEFAULT 'O'
)
GO
CREATE FUNCTION dbo.fnBizDate() RETURNS datetime
AS
BEGIN
    DECLARE @d datetime
    SELECT @d = CONVERT(datetime, SettingValue, 120) FROM AppSettings WHERE SettingKey = 'BusinessDate'
    RETURN ISNULL(@d, CONVERT(datetime, CONVERT(varchar(10), GETDATE(), 120), 120))
END
GO
