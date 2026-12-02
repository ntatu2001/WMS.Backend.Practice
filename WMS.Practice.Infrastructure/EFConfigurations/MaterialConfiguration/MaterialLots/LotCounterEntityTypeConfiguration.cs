namespace WMS.Practice.Infrastructure.EFConfigurations.MaterialConfiguration
{
    public class LotCounterEntityTypeConfiguration : IEntityTypeConfiguration<LotCounter>
    {
        public void Configure(EntityTypeBuilder<LotCounter> builder)
        {
            builder.ToTable("LotCounters");

            builder.HasKey(e => e.Id);

            builder.Property(e => e.Id)
                   .ValueGeneratedOnAdd();

            builder.Property(e => e.Prefix)
                   .IsRequired()
                   .HasMaxLength(10);

            builder.Property(e => e.CounterDate)
                   .IsRequired()
                   .HasColumnType("date");

            builder.Property(e => e.LastSequence)
                   .IsRequired();

            builder.HasIndex(e => new { e.Prefix, e.CounterDate })
                   .IsUnique();
        }
    }
}
