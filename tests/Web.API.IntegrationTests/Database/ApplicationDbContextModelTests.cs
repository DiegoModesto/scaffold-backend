using Infra.Database;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace Web.API.IntegrationTests.Database;

/// <summary>
/// Guards against schema drift: the EF model must match the latest migration snapshot. A mapping
/// change (e.g. a value object converter that renames a column) turns this red until a migration
/// is added. No database connection is opened.
/// </summary>
public class ApplicationDbContextModelTests
{
    [Fact]
    public void Model_Should_HaveNoPendingChanges_AgainstLatestMigration()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=model-check;Username=x;Password=x")
            .UseSnakeCaseNamingConvention()
            .Options;

        using var context = new ApplicationDbContext(options);

        context.Database.HasPendingModelChanges().ShouldBeFalse();
    }
}
