/*
    SkillSwap - database setup (SQL Server / Azure SQL)
    Safe to run many times: it only creates or adds what is missing and never drops data.
    ASP.NET Core Identity tables come from the EF Core migrations and must exist first
    (the app applies them automatically when Database:AutoInitialize is true).
*/
IF OBJECT_ID('dbo.Skills', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Skills
    (
        SkillId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Title NVARCHAR(100) NOT NULL,
        Description NVARCHAR(1000) NOT NULL,
        Category NVARCHAR(50) NOT NULL,
        StudentId NVARCHAR(450) NOT NULL
    );
END
GO
IF COL_LENGTH('dbo.Skills', 'Level') IS NULL
    ALTER TABLE dbo.Skills ADD [Level] NVARCHAR(20) NOT NULL CONSTRAINT DF_Skills_Level DEFAULT('Beginner');
GO
IF COL_LENGTH('dbo.Skills', 'ListingType') IS NULL
    ALTER TABLE dbo.Skills ADD ListingType NVARCHAR(10) NOT NULL CONSTRAINT DF_Skills_ListingType DEFAULT('Teach');
GO
IF OBJECT_ID('dbo.Notifications', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Notifications
    (
        NotificationId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId NVARCHAR(450) NOT NULL,
        Message NVARCHAR(500) NOT NULL,
        Link NVARCHAR(500) NULL,
        IsRead BIT NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT(0),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT FK_Notifications_AspNetUsers FOREIGN KEY (UserId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_Notifications_UserId_CreatedAt ON dbo.Notifications(UserId, CreatedAt DESC);
END
GO
IF OBJECT_ID('dbo.ExchangeRequests', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ExchangeRequests
    (
        RequestId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        SenderId NVARCHAR(450) NOT NULL,
        ReceiverId NVARCHAR(450) NOT NULL,
        SkillId INT NOT NULL,
        SkillTitle NVARCHAR(100) NOT NULL,
        OfferedSkillTitle NVARCHAR(100) NOT NULL,
        Message NVARCHAR(500) NOT NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_ExchangeRequests_Status DEFAULT('Pending'),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_ExchangeRequests_CreatedAt DEFAULT(SYSUTCDATETIME()),
        RespondedAt DATETIME2 NULL,
        CONSTRAINT FK_ExchangeRequests_Sender FOREIGN KEY (SenderId) REFERENCES dbo.AspNetUsers(Id),
        CONSTRAINT FK_ExchangeRequests_Receiver FOREIGN KEY (ReceiverId) REFERENCES dbo.AspNetUsers(Id)
    );

    CREATE INDEX IX_ExchangeRequests_Sender ON dbo.ExchangeRequests(SenderId);
    CREATE INDEX IX_ExchangeRequests_Receiver ON dbo.ExchangeRequests(ReceiverId);
END
GO
IF OBJECT_ID('dbo.LearningPlanItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LearningPlanItems
    (
        LearningPlanItemId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId NVARCHAR(450) NOT NULL,
        SkillId INT NOT NULL,
        CONSTRAINT FK_LearningPlanItems_AspNetUsers FOREIGN KEY (UserId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_LearningPlanItems_User ON dbo.LearningPlanItems(UserId, SkillId);
END
GO
IF OBJECT_ID('dbo.AvailabilitySlots', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.AvailabilitySlots
    (
        AvailabilitySlotId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId NVARCHAR(450) NOT NULL,
        Slot NVARCHAR(30) NOT NULL,
        CONSTRAINT FK_AvailabilitySlots_AspNetUsers FOREIGN KEY (UserId)
            REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_AvailabilitySlots_User ON dbo.AvailabilitySlots(UserId);
END
GO

IF OBJECT_ID('dbo.LearningSessions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LearningSessions
    (
        SessionId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        RequestId INT NOT NULL,
        ProposedById NVARCHAR(450) NOT NULL,
        ScheduledAt DATETIME2 NOT NULL,
        DurationMinutes INT NOT NULL CONSTRAINT DF_LearningSessions_Duration DEFAULT(60),
        Topic NVARCHAR(100) NOT NULL,
        MeetingLink NVARCHAR(300) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_LearningSessions_Status DEFAULT('Proposed'),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_LearningSessions_CreatedAt DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT FK_LearningSessions_Request FOREIGN KEY (RequestId) REFERENCES dbo.ExchangeRequests(RequestId)
    );

    CREATE INDEX IX_LearningSessions_Request ON dbo.LearningSessions(RequestId);
END
GO
IF OBJECT_ID('dbo.Ratings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Ratings
    (
        RatingId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        SessionId INT NOT NULL,
        RaterId NVARCHAR(450) NOT NULL,
        RateeId NVARCHAR(450) NOT NULL,
        Stars INT NOT NULL CONSTRAINT CK_Ratings_Stars CHECK (Stars BETWEEN 1 AND 5),
        Comment NVARCHAR(500) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Ratings_CreatedAt DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT FK_Ratings_Session FOREIGN KEY (SessionId) REFERENCES dbo.LearningSessions(SessionId),
        CONSTRAINT UQ_Ratings_Session_Rater UNIQUE (SessionId, RaterId)
    );

    CREATE INDEX IX_Ratings_Ratee ON dbo.Ratings(RateeId);
END
GO
