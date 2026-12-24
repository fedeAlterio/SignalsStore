using Microsoft.EntityFrameworkCore;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.DataAccess.Entities;

namespace SignalStore.Engine.DataAccess;

public sealed class SignalStoreDbContext(DbContextOptions<SignalStoreDbContext> options) : DbContext(options)
{
    const string OrdinalCollation = "C";

    public DbSet<ScriptPackageEntity> ScriptPackages => Set<ScriptPackageEntity>();

    public DbSet<SpacePartitionEntity> SpacePartitions => Set<SpacePartitionEntity>();

    public DbSet<SpaceEntity> Spaces => Set<SpaceEntity>();

    public DbSet<IndexedVariableEntity> IndexedVariables => Set<IndexedVariableEntity>();

    public DbSet<IndexedVariableTagEntity> IndexedVariableTags => Set<IndexedVariableTagEntity>();

    public DbSet<IndexedNamespaceEntity> IndexedNamespaces => Set<IndexedNamespaceEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ScriptPackageEntity>(package =>
        {
            package.ToTable("script_packages");
            package.HasKey(entity => entity.Id);
            package.Property(entity => entity.Id).HasColumnName("id").ValueGeneratedNever();
            package.Property(entity => entity.SpaceId).HasColumnName("space_id");
            package.Property(entity => entity.ScriptKind).HasColumnName("script_kind").HasMaxLength(ScriptPackageEntity.MaximumScriptKindLength);
            package.Property(entity => entity.Fingerprint).HasColumnName("fingerprint").HasMaxLength(ScriptPackageEntity.MaximumFingerprintLength);
            package.Property(entity => entity.Image).HasColumnName("image");
            package.Property(entity => entity.PackagedScriptsJson).HasColumnName("scripts").HasColumnType("jsonb");
            package.HasIndex(entity => entity.SpaceId);
        });

        modelBuilder.Entity<SpaceEntity>(space =>
        {
            space.ToTable("spaces");
            space.HasKey(entity => entity.Id);
            space.Property(entity => entity.Id).HasColumnName("id").ValueGeneratedNever();
            space.Property(entity => entity.Name).HasColumnName("name").HasMaxLength(SpaceName.MaximumLength);
            space.Property(entity => entity.CreatedAt).HasColumnName("created_at");
            space.Property(entity => entity.DeletionRequestedAt).HasColumnName("deletion_requested_at");
            space.HasIndex(entity => entity.Name).IsUnique().HasFilter("deletion_requested_at IS NULL");
        });
        modelBuilder.Entity<SpacePartitionEntity>(partition =>
        {
            partition.ToTable("space_partitions");
            partition.HasKey(entity => new { entity.SpaceId, entity.NamespacePath });
            partition.Property(entity => entity.SpaceId).HasColumnName("space_id");
            partition.Property(entity => entity.NamespacePath).HasColumnName("namespace_path").HasMaxLength(SpacePartitionEntity.MaximumNamespacePathLength);
        });

        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.Entity<IndexedVariableEntity>(variable =>
        {
            variable.ToTable("indexed_variables");
            variable.HasKey(entity => new { entity.SpaceId, entity.Path });
            variable.Property(entity => entity.SpaceId).HasColumnName("space_id");
            variable.Property(entity => entity.Path).HasColumnName("path").HasMaxLength(IndexedVariableEntity.MaximumPathLength).UseCollation(OrdinalCollation);
            variable.Property(entity => entity.OwnerNamespacePath).HasColumnName("owner_namespace_path").HasMaxLength(IndexedVariableEntity.MaximumPathLength);
            variable.Property(entity => entity.TypeName).HasColumnName("type_name").HasMaxLength(IndexedVariableEntity.MaximumTypeNameLength);
            variable.Property(entity => entity.Kind).HasColumnName("kind").HasMaxLength(IndexedVariableEntity.MaximumKindLength);
            variable.Property(entity => entity.SearchText).HasColumnName("search_text");
            variable.Property(entity => entity.CreatedAt).HasColumnName("created_at");
            variable.HasIndex(entity => new { entity.SpaceId, entity.OwnerNamespacePath });
            variable.HasIndex(entity => new { entity.SpaceId, entity.CreatedAt, entity.Path });
            variable.HasIndex(entity => entity.SearchText).HasMethod("gin").HasOperators("gin_trgm_ops");
        });

        modelBuilder.Entity<IndexedVariableTagEntity>(tag =>
        {
            tag.ToTable("indexed_variable_tags");
            tag.HasKey(entity => new { entity.SpaceId, entity.Tag, entity.Path });
            tag.Property(entity => entity.SpaceId).HasColumnName("space_id");
            tag.Property(entity => entity.Tag).HasColumnName("tag").HasMaxLength(IndexedVariableTagEntity.MaximumTagLength).UseCollation(OrdinalCollation);
            tag.Property(entity => entity.Path).HasColumnName("path").HasMaxLength(IndexedVariableEntity.MaximumPathLength).UseCollation(OrdinalCollation);
            tag.HasOne<IndexedVariableEntity>().WithMany().HasForeignKey(entity => new { entity.SpaceId, entity.Path }).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<IndexedNamespaceEntity>(indexed =>
        {
            indexed.ToTable("indexed_namespaces");
            indexed.HasKey(entity => new { entity.SpaceId, entity.Path });
            indexed.Property(entity => entity.SpaceId).HasColumnName("space_id");
            indexed.Property(entity => entity.Path).HasColumnName("path").HasMaxLength(IndexedNamespaceEntity.MaximumPathLength).UseCollation(OrdinalCollation);
            indexed.Property(entity => entity.OwnerNamespacePath).HasColumnName("owner_namespace_path").HasMaxLength(IndexedNamespaceEntity.MaximumPathLength);
            indexed.Property(entity => entity.Description).HasColumnName("description").HasMaxLength(IndexedNamespaceEntity.MaximumDescriptionLength);
            indexed.Property(entity => entity.SearchText).HasColumnName("search_text");
            indexed.HasIndex(entity => new { entity.SpaceId, entity.OwnerNamespacePath });
            indexed.HasIndex(entity => entity.SearchText).HasMethod("gin").HasOperators("gin_trgm_ops");
        });
    }
}
