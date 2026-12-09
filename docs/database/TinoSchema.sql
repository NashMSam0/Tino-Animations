IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116100240_InitialCatalogue'
)
BEGIN
    IF SCHEMA_ID(N'catalogue') IS NULL EXEC(N'CREATE SCHEMA [catalogue];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116100240_InitialCatalogue'
)
BEGIN
    CREATE TABLE [catalogue].[Stories] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Slug] nvarchar(200) NOT NULL,
        [Synopsis] nvarchar(4000) NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Stories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116100240_InitialCatalogue'
)
BEGIN
    CREATE INDEX [IX_Stories_IsPublished_Title_Id] ON [catalogue].[Stories] ([IsPublished], [Title], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116100240_InitialCatalogue'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Stories_Slug] ON [catalogue].[Stories] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116100240_InitialCatalogue'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116100240_InitialCatalogue', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129110207_AddBillingIdentityAndPurchases'
)
BEGIN
    IF SCHEMA_ID(N'billing') IS NULL EXEC(N'CREATE SCHEMA [billing];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129110207_AddBillingIdentityAndPurchases'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129110207_AddBillingIdentityAndPurchases'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129110207_AddBillingIdentityAndPurchases'
)
BEGIN
    CREATE TABLE [billing].[Customers] (
        [Id] uniqueidentifier NOT NULL,
        [ExternalUserId] nvarchar(200) NOT NULL,
   ãù¶‰ËkºwµçA…±±½İ±¥ÍÑ•‰É½İÍ•È=É¥¥¹€ì½½­¥•Ì…É”!QQ@µ½¹±ä°Í•ÕÉ”…¹É½ÍÌµÍ¥Ñ”½µÁ…Ñ¥‰±”¥¸ÁÉ½‘ÕÑ¥½¸¸((ŒŒ•Á±½åµ•¹Ğ½É‘•È((Ä¸1¥¹¬Ñ¡”¥¹Ñ•¹‘•¥Ñ!ÕˆÉ•Á½Í¥Ñ½Éä…¹‰É…¹ Ñ¼Ñ¡”Y•É•°™É½¹Ñ•¹…¹A$¡½ÍĞ¸(È¸½¹™¥ÕÉ”Ñ¡”MÕÁ…‰…Í”A½ÍÑÉ•ME0½¹¹•Ñ¥½¸ÍÑÉ¥¹œ¥¸Ñ¡”A$¡½ÍĞÌÍ•É•Ğµ…¹…•È…¹ÁÉ½Ù¥Í¥½¸ÁÉ¥Ù…Ñ”Á•ÉÍ¥ÍÑ•¹Ğµ•‘¥„ÍÑ½É…”¸½¹™¥ÕÉ”Í•É•ÑÌÑ¡É½Õ Ñ¡”¡½ÍÑ¥¹œ‘…Í¡‰½…É‘Ì°¹½Ğ¥Ğ¸(Ì¸UÁ±½…ÁÉ¥Ù…Ñ”µ•‘¥„™¥±•Ì¸½¹™¥É´Ñ¡”Í•ÉÙ¥”…¸É•…Ñ¡•´…Ğ	½½­5•‘¥„éI½½ÑA…Ñ¡€¸(Ğ¸ÁÁ±äÑ¡”½É”µ¥É…Ñ¥½¹Ì°¥¹±Õ‘¥¹œ…Ñ…±½Õ”Í••‘Ì¸Y•É¥™ä€½…Á¤½ØÄ½¡•…±Ñ ½É•…‘å€¸(Ô¸½¹™¥ÕÉ”Ñ¡”™É½¹Ñ•¹A$½É¥¥¸…¹Ñ¡”µ…Ñ¡¥¹œA$=IL½É¥¥¸¸Q•ÍĞ…½Õ¹Ğ½½­¥•Ì½¸Ñ¡”‘•Á±½å•!QQAL‘½µ…¥¹Ì¸(Ø¸Q•ÍĞÁÉ•Ù¥•ÜÁ…•Ì°™Õ±°µ‰½½¬‘•¹¥…°İ¥Ñ¡½ÕĞ…¸•¹Ñ¥Ñ±•µ•¹Ğ°…¹™Õ±°µ‰½½¬…•ÍÌİ¥Ñ …¸•¹Ñ¥Ñ±•µ•¹Ğ¸(Ü¸™Ñ•Èµ•É¡…¹ĞÍ•ÑÕÀ…¹Á…åµ•¹Ğ½İ•‰¡½½¬Ù•É¥™¥…Ñ¥½¸°Í•Ğ	¥±±¥¹œéM…±•Í¹…‰±•õÑÉÕ•€…¹ÁÕ‰±¥Í Ñ¡”…ÁÁÉ½Ù•…Ñ…±½Õ”¸((ŒŒ!½ÍÑ¥¹œ¹½Ñ•Ì()Q¡”MÕÁ…‰…Í”É•”ÁÉ½©•ĞÕÉÉ•¹Ñ±ä¡…Ì€ÔÀÀ5½˜‘…Ñ…‰…Í”ÍÑ½É…”°µ…äÁ…ÕÍ”…™Ñ•È„İ••¬½˜±½Ü…Ñ¥Ù¥Ñä°¡…Ì¹¼ÁÉ½‘ÕÑ¥½¸M1…¹¹¼…ÕÑ½µ…Ñ¥Œ‰…­ÕÁÌ¸I•Ù¥•ÜÕÉÉ•¹ĞÁ±…¸Ñ•ÉµÌ…¹½¹™¥ÕÉ”…¸…ÁÁÉ½ÁÉ¥…Ñ”Á…¥Á±…¸°‰…­ÕÀÍÑÉ…Ñ•ä…¹½Á•É…Ñ¥½¹…°µ½¹¥Ñ½É¥¹œ‰•™½É”±…Õ¹ ¸Q¡”™É½¹Ñ•¹…¹A$¡½ÍÑ¥¹œµ…ä¡…Ù”Í•Á…É…Ñ”¡…É•Ì…¹±¥µ¥ÑÌ¸()Mİ…•ÈÉ•µ…¥¹Ì•Ù•±½Áµ•¹Ğµ½¹±ä¸UÍ”€½…Á¤½ØÄ½¡•…±Ñ ½±¥Ù•€™½ÈÁÉ½•ÍÌ¡•…±Ñ …¹€½…Á¤½ØÄ½¡•…±Ñ ½É•…‘å€™½È‘…Ñ…‰…Í”½Í¡•µ„½¹¹•Ñ¥Ù¥Ñä¸-••À‘…Ñ…‰…Í”É•‘•¹Ñ¥…±Ì°Á…åµ•¹ĞÍ•É•ÑÌ…¹ÁÉ¥Ù…Ñ”µ•‘¥„½ÕĞ½˜Í½ÕÉ”½¹ÑÉ½°¸(