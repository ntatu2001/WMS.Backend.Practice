namespace WMS.Practice.Infrastructure.EFConfigurations.TransferConfiguration
{
    public class TransferSubLotEntityTypeConfiguration : IEntityTypeConfiguration<TransferSubLot>
    {
        public void Configure(EntityTypeBuilder<TransferSubLot> builder)
        {
            builder.ToTable("TransferSubLots");

            builder.HasKey(e => e.TransferSubLotId);

            builder.Property(e => e.Quantity)
                   .IsRequired();

            builder.HasOne(e => e.TransferEntry)
                   .WithMany(x => x.SubLots)
                   .HasForeignKey(e => e.TransferEntryId)
                   .IsRequired()
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
