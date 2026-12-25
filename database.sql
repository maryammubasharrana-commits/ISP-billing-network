IF DB_ID('NetFlowDB') IS NULL CREATE DATABASE NetFlowDB;
GO
USE NetFlowDB;
GO
CREATE TABLE Packages(Id VARCHAR(20) PRIMARY KEY, Name NVARCHAR(50) NOT NULL, Price INT NOT NULL,
  Stock INT NOT NULL DEFAULT 0 CHECK(Stock>=0));
INSERT Packages(Id,Name,Price) VALUES('basic','Basic',1500),('silver','Silver',2500),('gold','Gold',3500),('premium','Premium',5500);

CREATE TABLE StockPurchases(Id INT IDENTITY PRIMARY KEY, PackageId VARCHAR(20) NOT NULL REFERENCES Packages(Id),
  Quantity INT NOT NULL CHECK(Quantity>0), UnitCost INT NOT NULL CHECK(UnitCost>=0), BoughtAt DATETIME2 NOT NULL DEFAULT SYSDATETIME());

CREATE TABLE Customers(Id INT IDENTITY PRIMARY KEY, Name NVARCHAR(100) NOT NULL, Phone VARCHAR(20) NOT NULL UNIQUE,
  Email NVARCHAR(150) NOT NULL UNIQUE, Address NVARCHAR(200) NOT NULL, City NVARCHAR(80) NOT NULL,
  Role VARCHAR(10) NOT NULL CHECK(Role IN('Customer','Admin')), PasswordHash VARCHAR(200) NOT NULL,
  Approved BIT NOT NULL DEFAULT 0, UsedMb BIGINT NOT NULL DEFAULT 0,
  PlanId VARCHAR(20) NULL REFERENCES Packages(Id), NextBillDate DATE NULL);

CREATE TABLE PaymentRequests(Id INT IDENTITY PRIMARY KEY, CustomerKey NVARCHAR(150) NOT NULL, CustomerName NVARCHAR(100) NOT NULL,
  PlanId VARCHAR(20) NOT NULL REFERENCES Packages(Id), PlanName NVARCHAR(50) NOT NULL, Amount INT NOT NULL,
  TransactionId VARCHAR(20) NOT NULL, PayerNumber VARCHAR(20) NOT NULL, Status VARCHAR(20) NOT NULL,
  Code VARCHAR(6) NULL, CodeSentAt DATETIME2 NOT NULL, Attempts INT NOT NULL DEFAULT 0, CreatedAt DATETIME2 NOT NULL);
CREATE UNIQUE INDEX UX_Transaction ON PaymentRequests(TransactionId) WHERE Status IN('Paid','Approved','Rejected');

CREATE TABLE Bills(Id INT IDENTITY PRIMARY KEY, CustomerId INT NOT NULL REFERENCES Customers(Id),
  PlanId VARCHAR(20) NOT NULL REFERENCES Packages(Id), Amount INT NOT NULL, Status VARCHAR(10) NOT NULL DEFAULT 'Unpaid',
  CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(), PaidAt DATETIME2 NULL);

CREATE TABLE Complaints(Id INT IDENTITY PRIMARY KEY, CustomerKey NVARCHAR(150) NOT NULL, CustomerName NVARCHAR(100) NOT NULL,
  Text NVARCHAR(500) NOT NULL, Status VARCHAR(10) NOT NULL, CreatedAt DATETIME2 NOT NULL);
GO
-- Give a package to a customer: takes 1 from stock and makes the first bill. Returns 0 if no stock.
CREATE PROCEDURE AssignPlan @CustomerId INT, @PlanId VARCHAR(20) AS
BEGIN
  SET NOCOUNT ON; SET XACT_ABORT ON;
  BEGIN TRAN;
  DECLARE @Old VARCHAR(20) = (SELECT PlanId FROM Customers WITH (UPDLOCK) WHERE Id=@CustomerId AND Role='Customer');
  IF @Old=@PlanId BEGIN COMMIT; SELECT 1; RETURN; END
  UPDATE Packages SET Stock=Stock-1 WHERE Id=@PlanId AND Stock>0
    AND EXISTS(SELECT 1 FROM Customers WHERE Id=@CustomerId AND Role='Customer');
  IF @@ROWCOUNT=0 BEGIN COMMIT; SELECT 0; RETURN; END
  UPDATE Packages SET Stock=Stock+1 WHERE Id=@Old;
  UPDATE Bills SET Status='Cancelled' WHERE CustomerId=@CustomerId AND Status='Unpaid';
  UPDATE Customers SET PlanId=@PlanId, NextBillDate=DATEADD(MONTH,1,CAST(GETDATE() AS DATE)) WHERE Id=@CustomerId;
  INSERT Bills(CustomerId,PlanId,Amount) SELECT @CustomerId,Id,Price FROM Packages WHERE Id=@PlanId;
  COMMIT; SELECT 1;
END
GO
-- A verified payment: activates the package, marks the bill Paid and lets the customer in.
CREATE PROCEDURE ApprovePayment @PaymentId INT AS
BEGIN
  SET NOCOUNT ON; SET XACT_ABORT ON;
  BEGIN TRAN;
  DECLARE @Cid INT, @Plan VARCHAR(20), @Ok INT = 1;
  SELECT @Cid=c.Id, @Plan=p.PlanId FROM PaymentRequests p WITH (UPDLOCK)
    JOIN Customers c ON c.Email=p.CustomerKey WHERE p.Id=@PaymentId AND p.Status='Paid';
  IF @Cid IS NULL BEGIN ROLLBACK; SELECT 0; RETURN; END
  IF ISNULL((SELECT PlanId FROM Customers WHERE Id=@Cid),'')<>@Plan
  BEGIN
    DECLARE @R TABLE(Ok INT);
    INSERT @R EXEC AssignPlan @Cid,@Plan;
    SELECT @Ok=Ok FROM @R;
  END
  ELSE IF NOT EXISTS(SELECT 1 FROM Bills WHERE CustomerId=@Cid AND Status='Unpaid')
  BEGIN  -- paid in advance
    INSERT Bills(CustomerId,PlanId,Amount) SELECT @Cid,Id,Price FROM Packages WHERE Id=@Plan;
    UPDATE Customers SET NextBillDate=DATEADD(MONTH,1,NextBillDate) WHERE Id=@Cid;
  END
  IF @Ok=0 BEGIN ROLLBACK; SELECT 0; RETURN; END
  UPDATE Bills SET Status='Paid', PaidAt=SYSDATETIME()
    WHERE Id=(SELECT MIN(Id) FROM Bills WHERE CustomerId=@Cid AND Status='Unpaid');
  UPDATE PaymentRequests SET Status='Approved' WHERE Id=@PaymentId;
  UPDATE Customers SET Approved=1 WHERE Id=@Cid;
  COMMIT; SELECT 1;
END
GO
CREATE PROCEDURE CancelPlan @CustomerId INT AS
BEGIN
  SET NOCOUNT ON; SET XACT_ABORT ON;
  BEGIN TRAN;
  UPDATE p SET Stock=Stock+1 FROM Packages p JOIN Customers c ON c.PlanId=p.Id WHERE c.Id=@CustomerId;
  UPDATE Bills SET Status='Cancelled' WHERE CustomerId=@CustomerId AND Status='Unpaid';
  UPDATE Customers SET PlanId=NULL, NextBillDate=NULL, Approved=0 WHERE Id=@CustomerId;
  COMMIT;
END
GO
-- Monthly bills for everyone whose bill date has arrived.
CREATE PROCEDURE GenerateBills AS
BEGIN
  SET NOCOUNT ON; SET XACT_ABORT ON;
  BEGIN TRAN;
  DECLARE @Due TABLE(Id INT, PlanId VARCHAR(20));
  UPDATE Customers SET NextBillDate=DATEADD(MONTH,1,NextBillDate)
    OUTPUT inserted.Id, inserted.PlanId INTO @Due
    WHERE PlanId IS NOT NULL AND NextBillDate<=CAST(GETDATE() AS DATE);
  INSERT Bills(CustomerId,PlanId,Amount) SELECT d.Id,p.Id,p.Price FROM @Due d JOIN Packages p ON p.Id=d.PlanId;
  COMMIT;
END
GO
