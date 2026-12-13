using MarquitoUtils.Main.Cache;
using MarquitoUtils.Main.Common.Tools;
using MarquitoUtils.Main.Sql.Context;
using MarquitoUtils.Main.Sql.Entities;
using MarquitoUtils.Main.Sql.Entities.Translations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MarquitoUtils.Main.Sql.Services
{
    /// <summary>
    /// Entity service, for get, update, insert or delete entities
    /// </summary>
    public class EntityService : IEntityService
    {
        public DefaultDbContext DbContext { get; set; }
        public EntityCache EntityCache { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="EntityService"/> class.
        /// </summary>
        /// <param name="dbContext">The database context used by the service.</param>
        public EntityService(DefaultDbContext dbContext)
        {
            this.DbContext = dbContext;
        }

        private ISet<string> GetIncludes<T>()
        {
            ISet<string> includes = new HashSet<string>();

            // Get list properties, and includes data
            typeof(T).GetProperties()
                .Where(prop => prop.PropertyType.IsAnEntityType() || prop.PropertyType.IsGenericDbCollectionType()).ToList()
                .ForEach(prop =>
                {
                    if (prop.PropertyType.IsEquivalentTo(typeof(TranslationField)))
                    {
                        includes.Add(prop.Name);
                        includes.Add($"{prop.Name}.{nameof(TranslationField.Translations)}");
                    }
                    else
                    {
                        includes.Add($"{prop.Name}");
                    }
                });

            return includes;
        }

        public T? FindEntityById<T>(int id, bool ignoreCache = false)
            where T : Entity, IEntity
        {
            return this.GetEntityList<T>(new List<Func<T, bool>>(), this.GetIncludes<T>(), ignoreCache)
                .SingleOrDefault(entity => entity.Id == id);
        }

        public List<T> FindEntitiesByIds<T>(List<int> ids, bool ignoreCache = false)
            where T : Entity, IEntity
        {
            List<T> entitiesFound = default(List<T>);

            List<T> entities = this.GetEntityList<T>(ignoreCache);

            if (Utils.IsNotEmpty(entities))
            {
                entitiesFound = entities.Where(entity => ids.Contains(entity.Id)).ToList();
            }

            return entitiesFound;
        }

        public T? FindEntityByUniqueConstraint<T>(List<PropertyConstraint<T>> constraints, bool ignoreCache = false)
            where T : Entity, IEntity
        {
            return this.FindEntityByUniqueConstraint<T>(ignoreCache, constraints.ToArray());
        }

        public T? FindEntityByUniqueConstraint<T>(bool ignoreCache = false, params PropertyConstraint<T>[] constraints)
            where T : Entity, IEntity
        {
            T? entity = null;

            List<T> entities = this.GetEntityList<T>(ignoreCache);

            if (Utils.IsNotEmpty(entities))
            {
                entity = entities.Where(entity => this.MatchUniqueConstraint(entity, constraints))
                    .FirstOrDefault();
            }

            return entity;
        }

        /// <summary>
        /// Entity match the type ?
        /// </summary>
        /// <typeparam name="T">The type to match</typeparam>
        /// <param name="entity">The entity</param>
        /// <returns>Entity match the type ?</returns>
        private bool MatchEntityType<T>(object entity) where T : Entity, IEntity
        {
            return entity is T;
        }

        public bool MatchUniqueConstraint<T>(T entity, params PropertyConstraint<T>[] constraints)
            where T : Entity, IEntity
        {
            bool matchConstraints = true;

            foreach (PropertyConstraint<T> constraint in constraints)
            {
                object fieldValue;

                if (typeof(T).Equals(constraint.OwnerType))
                {
                    // The constraint apply to the entity
                    fieldValue = entity.GetFieldValue<object>(constraint.PropertyName);
                }
                else
                {
                    // The constraint apply to a sub entity
                    Entity subEntity = entity.GetFieldValue<Entity>(constraint.ParentPropertyName);

                    fieldValue = subEntity.GetFieldValue<object>(constraint.PropertyName);
                }

                if (fieldValue is string)
                {
                    string strFieldValueAsString = Utils.GetAsString(fieldValue);
                    string strConstraintValue = Utils.GetAsString(constraint.Value).Replace("\n", "\r\n");
                    if (!constraint.CaseSensitive)
                    {
                        strFieldValueAsString = strFieldValueAsString.ToLower();
                        strConstraintValue = strConstraintValue.ToLower();
                    }

                    if (!strFieldValueAsString.Trim()
                        .Equals(strConstraintValue.Trim()))
                    {
                        matchConstraints = false;
                        break;
                    }
                }
                else if (!fieldValue.Equals(constraint.Value))
                {
                    matchConstraints = false;
                    break;
                }
            }

            return matchConstraints;
        }

        public void PersistEntity<T>(T entity, bool useIdentityInsert = false) where T : Entity, IEntity
        {
            // Persist entity with identity insert, we need to set the Id of the entity,
            // and we need to get the max Id of the entity type from the database
            if (useIdentityInsert)
            {
                if (Utils.IsNotNull(entity.Id))
                {
                    int newId = 1;

                    List<T> entities = this.GetEntityList<T>(true);

                    if (Utils.IsNotEmpty(entities))
                    {

                        newId = entities.Max(entity => entity.Id) + 1;
                    }

                    this.DbContext.Set<T>().Add(entity);

                    entity.Id = newId;
                }
            }
            // Persist entity without identity insert
            else
            {
                this.DbContext.Set<T>().Add(entity);
            }
        }

        public List<T> GetEntityList<T>(bool ignoreCache = false) where T : Entity, IEntity
        {
            return this.GetEntityList<T>(new List<Func<T, bool>>(), this.GetIncludes<T>(), ignoreCache);
        }

        public List<T> GetEntityList<T>(List<Func<T, bool>> filters, ISet<string> includes, bool ignoreCache = false) where T : Entity, IEntity
        {
            List<T> entityList = new List<T>();

            if (!this.DbContext.UseCache || ignoreCache)
            {

                if (Utils.IsNotEmpty(this.DbContext.ChangeTracker.Entries()))
                {
                    entityList.AddRange(this.DbContext.ChangeTracker.Entries()
                        .Where(entry => this.MatchEntityType<T>(entry.Entity))
                        .Select(entry => (T)entry.Entity)
                        .Where(this.ApplyFilters(filters))
                        .ToList());
                }

                this.ApplyIncludes(this.DbContext.Set<T>(), includes)
                    .Where(this.ApplyFilters(filters))
                    .Where(entity => !entityList.Select(e => e.EntityIdentityCode).Contains(entity.EntityIdentityCode))
                    .ForEach(entityList.Add);
            }
            else
            {
                entityList.AddRange(this.EntityCache.CacheMap[typeof(T)].Cast<T>());
            }

            return entityList.Distinct().ToList();
        }

        /// <summary>
        /// Apply filters
        /// </summary>
        /// <typeparam name="T">The entity type</typeparam>
        /// <param name="filters">Filters</param>
        /// <returns>Function for apply filters</returns>
        private Func<T, bool> ApplyFilters<T>(List<Func<T, bool>> filters) where T : Entity, IEntity
        {
            return entity =>
            {
                bool result = true;

                foreach (Func<T, bool> filter in filters)
                {
                    result = filter(entity);
                    if (!result)
                    {
                        break;
                    }
                }

                return result;
            };
        }

        /// <summary>
        /// Apply includes
        /// </summary>
        /// <typeparam name="T">The entity type</typeparam>
        /// <param name="dbSet">The DB set</param>
        /// <param name="includes">Includes</param>
        /// <returns>Function for apply includes</returns>
        private IQueryable<T> ApplyIncludes<T>(IQueryable<T> dbSet, ISet<string> includes) where T : Entity, IEntity
        {
            foreach (string include in includes)
            {
                dbSet = dbSet.Include(include);
            }

            return dbSet;
        }

        public void DeleteEntity<T>(T entity) where T : Entity, IEntity
        {
            if (Utils.IsNotEmpty(this.DbContext.Set<T>()))
            {
                this.DbContext.Set<T>().Remove(entity);
            }
        }

        public bool FlushData(out Exception exception)
        {
            exception = null;

            using (IDbContextTransaction ts = this.DbContext.Database.BeginTransaction())
            {
                try
                {
                    this.DbContext.SaveChanges();

                    ts.Commit();

                    return true;
                }
                catch (Exception ex)
                {
                    exception = ex;
                    ts.Rollback();
                }
            }

            return false;
        }
    }
}
