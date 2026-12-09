using Auth.Infra.Database;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace Auth.API.IntegrationTests.Database;

/// <summary>
/// Guards against schema drift: the EF model must match the latest migration snapshot. Uses the
/// design-time factory, so the model is built exactly as <c>dotnet ef</c> builds it. No database
/// connection is opened.
/// </summary>
public class AuthDbContextModelTests
{
    [Fact]
    public void Model_Should_HaveNoPendingChanges_AgainstLatestMigration()
    {
        using AuthDbContext context = new AuthDbContextDesignTimeFactory().CreateDbContext([]);

        context.Database.HasPendingModelChanges().ShouldBeFalse();
    }
}
