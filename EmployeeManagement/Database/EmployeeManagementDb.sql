/* ============================================================================
   Employee Management - SQL Server schema + sample master data
   Equivalent to what EF Core creates from the model (see Data/AppDbContext.cs).
   Use this script OR let the application create the database - not both.
   ========================================================================== */
IF DB_ID(N'EmployeeManagementDb') IS NULL
    CREATE DATABASE [EmployeeManagementDb];
GO
USE [EmployeeManagementDb];
GO

CREATE TABLE [Departments] (
    [Id]   int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
);
CREATE UNIQUE INDEX [IX_Departments_Name] ON [Departments] ([Name]);

CREATE TABLE [Countries] (
    [Id]   int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Countries] PRIMARY KEY ([Id])
);
CREATE UNIQUE INDEX [IX_Countries_Name] ON [Countries] ([Name]);

CREATE TABLE [States] (
    [Id]        int IDENTITY(1,1) NOT NULL,
    [Name]      nvarchar(100) NOT NULL,
    [CountryId] int NOT NULL,
    CONSTRAINT [PK_States] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_States_Countries_CountryId] FOREIGN KEY ([CountryId]) REFERENCES [Countries] ([Id]) ON DELETE NO ACTION
);
CREATE UNIQUE INDEX [IX_States_CountryId_Name] ON [States] ([CountryId], [Name]);

CREATE TABLE [Locations] (
    [Id]      int IDENTITY(1,1) NOT NULL,
    [Pincode] nvarchar(6)   NOT NULL,
    [City]    nvarchar(150) NOT NULL,
    [StateId] int NOT NULL,
    CONSTRAINT [PK_Locations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Locations_States_StateId] FOREIGN KEY ([StateId]) REFERENCES [States] ([Id]) ON DELETE NO ACTION
);
CREATE UNIQUE INDEX [IX_Locations_Pincode_City] ON [Locations] ([Pincode], [City]);
CREATE INDEX [IX_Locations_StateId] ON [Locations] ([StateId]);

CREATE TABLE [Employees] (
    [Id]            int IDENTITY(1,1) NOT NULL,
    [Name]          nvarchar(100) NOT NULL,
    [Email]         nvarchar(256) NOT NULL,
    [DepartmentId]  int NOT NULL,
    [LocationId]    int NOT NULL,
    [PhotoFileName] nvarchar(100) NULL,
    [CreatedAtUtc]  datetime2 NOT NULL,
    [UpdatedAtUtc]  datetime2 NULL,
    CONSTRAINT [PK_Employees] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Employees_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Employees_Locations_LocationId] FOREIGN KEY ([LocationId]) REFERENCES [Locations] ([Id]) ON DELETE NO ACTION
);
CREATE UNIQUE INDEX [IX_Employees_Email] ON [Employees] ([Email]);
CREATE INDEX [IX_Employees_Name] ON [Employees] ([Name]);
CREATE INDEX [IX_Employees_DepartmentId] ON [Employees] ([DepartmentId]);
CREATE INDEX [IX_Employees_LocationId] ON [Employees] ([LocationId]);

CREATE TABLE [EmployeeExperiences] (
    [Id]             int IDENTITY(1,1) NOT NULL,
    [EmployeeId]     int NOT NULL,
    [CompanyName]    nvarchar(150)  NOT NULL,
    [Designation]    nvarchar(100)  NOT NULL,
    [StartDate]      date NOT NULL,
    [EndDate]        date NULL,
    [JobDescription] nvarchar(1000) NOT NULL,
    CONSTRAINT [PK_EmployeeExperiences] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EmployeeExperiences_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [CK_EmployeeExperiences_Dates] CHECK ([EndDate] IS NULL OR [EndDate] >= [StartDate])
);
CREATE INDEX [IX_EmployeeExperiences_EmployeeId] ON [EmployeeExperiences] ([EmployeeId]);

CREATE TABLE [Notifications] (
    [Id]           int IDENTITY(1,1) NOT NULL,
    [EventType]    nvarchar(30)   NOT NULL,
    [Channel]      nvarchar(30)   NOT NULL,
    [Recipient]    nvarchar(256)  NOT NULL,
    [Subject]      nvarchar(200)  NOT NULL,
    [Message]      nvarchar(2000) NOT NULL,
    [Status]       nvarchar(20)   NOT NULL,
    [Attempts]     int NOT NULL,
    [ErrorMessage] nvarchar(1000) NULL,
    [EmployeeId]   int NULL,       -- deliberately not a FK: notifications outlive deleted employees
    [EmployeeName] nvarchar(100) NULL,
    [IsRead]       bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [SentAtUtc]    datetime2 NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id])
);
CREATE INDEX [IX_Notifications_Channel_Status_IsRead] ON [Notifications] ([Channel], [Status], [IsRead]);
CREATE INDEX [IX_Notifications_CreatedAtUtc] ON [Notifications] ([CreatedAtUtc]);
GO

-- Seed / sample master data
SET IDENTITY_INSERT [Departments] ON;
INSERT INTO [Departments] ([Id],[Name]) VALUES
  (1, N'Engineering'),
  (2, N'Human Resources'),
  (3, N'Finance'),
  (4, N'Sales'),
  (5, N'Marketing'),
  (6, N'Operations'),
  (7, N'IT Support'),
  (8, N'Legal');
SET IDENTITY_INSERT [Departments] OFF;

SET IDENTITY_INSERT [Countries] ON;
INSERT INTO [Countries] ([Id],[Name]) VALUES (1, N'India');
SET IDENTITY_INSERT [Countries] OFF;

SET IDENTITY_INSERT [States] ON;
INSERT INTO [States] ([Id],[Name],[CountryId]) VALUES
  (1, N'Maharashtra', 1),
  (2, N'Karnataka', 1),
  (3, N'Delhi', 1),
  (4, N'Tamil Nadu', 1),
  (5, N'Gujarat', 1),
  (6, N'Telangana', 1),
  (7, N'West Bengal', 1);
SET IDENTITY_INSERT [States] OFF;

SET IDENTITY_INSERT [Locations] ON;
INSERT INTO [Locations] ([Id],[Pincode],[City],[StateId]) VALUES
  (1, N'400001', N'Fort', 1),
  (2, N'400001', N'Mumbai G.P.O.', 1),
  (3, N'400001', N'Horniman Circle', 1),
  (4, N'400050', N'Bandra West', 1),
  (5, N'400050', N'Pali Hill', 1),
  (6, N'400051', N'Bandra East', 1),
  (7, N'400070', N'Kurla West', 1),
  (8, N'411001', N'Pune G.P.O.', 1),
  (9, N'411001', N'Pune Camp', 1),
  (10, N'411014', N'Viman Nagar', 1),
  (11, N'411014', N'Kharadi', 1),
  (12, N'560001', N'Bangalore G.P.O.', 2),
  (13, N'560001', N'Raj Bhavan', 2),
  (14, N'560001', N'Vidhana Soudha', 2),
  (15, N'560034', N'Koramangala', 2),
  (16, N'560034', N'Ejipura', 2),
  (17, N'560103', N'Bellandur', 2),
  (18, N'110001', N'Connaught Place', 3),
  (19, N'110001', N'Parliament Street', 3),
  (20, N'110016', N'Hauz Khas', 3),
  (21, N'110016', N'IIT Delhi', 3),
  (22, N'600001', N'Chennai G.P.O.', 4),
  (23, N'600001', N'Flower Bazaar', 4),
  (24, N'600020', N'Adyar', 4),
  (25, N'600020', N'Indira Nagar', 4),
  (26, N'380001', N'Ahmedabad G.P.O.', 5),
  (27, N'380001', N'Khanpur', 5),
  (28, N'500001', N'Hyderabad G.P.O.', 6),
  (29, N'500001', N'Abids', 6),
  (30, N'500081', N'Madhapur', 6),
  (31, N'500081', N'HITEC City', 6),
  (32, N'700001', N'Kolkata G.P.O.', 7),
  (33, N'700001', N'Dalhousie', 7);
SET IDENTITY_INSERT [Locations] OFF;
GO
