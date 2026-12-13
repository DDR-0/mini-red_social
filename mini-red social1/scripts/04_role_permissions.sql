USE [MiniRedSocialDb];
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    BEGIN
        THROW 50001, 'La tabla __EFMigrationsHistory no existe. Ejecuta primero las migraciones del esquema.', 1;
    END;

    IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
    BEGIN
        THROW 50002, 'La tabla Roles no existe. Ejecuta primero las migraciones del esquema.', 1;
    END;

    IF NOT EXISTS (
        SELECT 1 FROM [dbo].[__EFMigrationsHistory]
        WHERE [MigrationId] = N'20261213190809_PermisosPorGrupo'
    )
    BEGIN
        IF COL_LENGTH(N'dbo.Roles', N'admin_screens') IS NULL
            ALTER TABLE [dbo].[Roles] ADD [admin_screens] bit NOT NULL DEFAULT CAST(0 AS bit);

        IF COL_LENGTH(N'dbo.Roles', N'api_read') IS NULL
            ALTER TABLE [dbo].[Roles] ADD [api_read] bit NOT NULL DEFAULT CAST(1 AS bit);

        IF COL_LENGTH(N'dbo.Roles', N'api_write') IS NULL
            ALTER TABLE [dbo].[Roles] ADD [api_write] bit NOT NULL DEFAULT CAST(0 AS bit);

        IF COL_LENGTH(N'dbo.Roles', N'groups_manage') IS NULL
            ALTER TABLE [dbo].[Roles] ADD [groups_manage] bit NOT NULL DEFAULT CAST(0 AS bit);

        IF COL_LENGTH(N'dbo.Roles', N'users_manage') IS NULL
            ALTER TABLE [dbo].[Roles] ADD [users_manage] bit NOT NULL DEFAULT CAST(0 AS bit);

        EXEC sys.sp_executesql N'
            UPDATE [dbo].[Roles]
            SET [api_read] = 1,
                [api_write] = 1,
                [users_manage] = 1,
                [groups_manage] = 1,
                [admin_screens] = 1
            WHERE LOWER(LTRIM(RTRIM([nombre]))) IN (N''admin'', N''administrator'', N''administrador'');

            UPDATE [dbo].[Roles]
            SET [api_read] = 1,
                [api_write] = 1
            WHERE LOWER(LTRIM(RTRIM([nombre]))) IN (N''editor'', N''moderator'', N''moderador'');
        ';

        INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
        VALUES (N'20261213190809_PermisosPorGrupo', N'9.0.20');
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO
