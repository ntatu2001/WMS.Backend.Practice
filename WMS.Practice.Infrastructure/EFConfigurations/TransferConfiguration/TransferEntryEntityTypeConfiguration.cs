namespace WMS.Practice.Infrastructure.EFConfigurations.TransferConfiguration
{
    public class TransferEntryEntityTypeConfiguration : IEntityTypeConfiguration<TransferEntry>
    {
        public void Configure(EntityTypeBuilder<TransferEntry> builder)
        {
            builder.ToTable("TransferEntries");

            builder.HasKey(e => e.TransferEntryId);

            builder.Property(e => e.MaterialName)
                   .IsRequired()
                   .HasMaxLength(255);

            builder.Property(e => e.TotalQuantity)
                   .IsRequired();

            builder.HasOne(e => e.TransferOrder)
                   .WithMany(x => x.Entries)
                   .HasForeignKey(e => e.TransferId)
                   .IsRequired()
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
