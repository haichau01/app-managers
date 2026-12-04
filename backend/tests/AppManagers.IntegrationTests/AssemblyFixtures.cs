using AppManagers.IntegrationTests.Database;

// Khởi động PostgreSQL một lần cho mọi lớp test, vì mỗi container mất vài giây
[assembly: AssemblyFixture(typeof(PostgreSqlFixture))]
