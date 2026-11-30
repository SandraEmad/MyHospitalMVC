DECLARE @path NVARCHAR(500) =
    CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500)) + N'\MyHospitalDb.bak';

PRINT @path;

BACKUP DATABASE MyHospitalDb TO DISK = @path WITH FORMAT, INIT;