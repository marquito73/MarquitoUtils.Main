using MarquitoUtils.Main.Files.Services;
using MarquitoUtils.Main.Sql.Entities;
using Microsoft.EntityFrameworkCore.Design;

namespace MarquitoUtils.Main.Sql.Context
{
    /// <summary>
    /// Creates database contexts using the default database configuration for the context type's assembly.
    /// </summary>
    /// <typeparam name="DB">The database context type to create; must derive from <see cref="DefaultDbContext"/>.</typeparam>
    public abstract class DefaultDbContextFactory<DB> : IDesignTimeDbContextFactory<DB>
        where DB : DefaultDbContext
    {
        /// <summary>
        /// Gets the file service used to retrieve the default database configuration for the context type's assembly.
        /// </summary>
        private IFileService FileService { get; } = new FileService();

        /// <summary>
        /// Creates a database context using the default database configuration.
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        /// <returns>The created database context.</returns>
        public DB CreateDbContext(string[] args)
        {
            DatabaseConfiguration databaseConfiguration =
                this.FileService.GetDefaultDatabaseConfiguration(typeof(DB).Assembly);

            return DefaultDbContext.GetDbContext<DB>(databaseConfiguration);
        }
    }
}
