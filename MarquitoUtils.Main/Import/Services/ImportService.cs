using MarquitoUtils.Main.Sql.Context;
using MarquitoUtils.Main.Sql.Entities;
using MarquitoUtils.Main.Sql.Services;
using System.Reflection;

namespace MarquitoUtils.Main.Import.Services
{
    /// <summary>
    /// Import service, with inheritance of the Entity service, for manage import of entities
    /// </summary>
    public class ImportService : EntityService, IImportService
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ImportService"/> class.
        /// </summary>
        /// <param name="dbContext">The database context used by the service.</param>
        public ImportService(DefaultDbContext dbContext) : base(dbContext)
        {
        }

        public Entity? FindEntityById(int id, Type entityType)
        {
            // Get the generic type definition
            MethodInfo method = base.GetType().GetMethods()
                .Where(method => method.Name.Equals(nameof(base.FindEntityById)))
                .Where(method => method.IsGenericMethod).First();

            // Build a method with the specific type argument you're interested in
            method = method.MakeGenericMethod(entityType);

            return (method.Invoke(this, new object[] { id }) as Entity);
        }

        public Entity FindEntityByUniqueConstraint(List<PropertyConstraint<Entity>> constraints, Type entityType)
        {
            // Get the generic type definition
            MethodInfo method = base.GetType().GetMethods()
                .Where(method => method.Name.Equals(nameof(base.FindEntityByUniqueConstraint)))
                .Where(method => method.IsGenericMethod).First();

            // Build a method with the specific type argument you're interested in
            method = method.MakeGenericMethod(entityType);

            return (method.Invoke(this, new object[] { constraints, true }) as Entity);
        }

        public void PersistEntity(Entity entity)
        {
            // Get the generic type definition
            MethodInfo method = base.GetType().GetMethods()
                .Where(method => method.Name.Equals(nameof(base.PersistEntity)))
                .Where(method => method.IsGenericMethod).First();

            // Build a method with the specific type argument you're interested in
            method = method.MakeGenericMethod(entity.GetType());

            method.Invoke(this, new object[] { entity });
        }

        public IQueryable GetEntityList(Type entityType)
        {
            // Get the generic type definition
            MethodInfo method = this.DbContext.GetType().GetMethods()
                .Where(method => method.Name.Equals(nameof(this.DbContext.Set))).First();

            // Build a method with the specific type argument you're interested in
            method = method.MakeGenericMethod(entityType);

            return (method.Invoke(this.DbContext, null) as IQueryable);
        }
    }
}
