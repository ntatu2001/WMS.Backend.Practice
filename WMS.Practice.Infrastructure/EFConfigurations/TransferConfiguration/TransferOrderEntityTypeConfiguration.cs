namespace WMS.Practice.Infrastructure.EFConfigurations.TransferConfiguration
{
    public class TransferOrderEntityTypeConfiguration : IEntityTypeConfiguration<TransferOrder>
    {
        public void Configure(EntityTypeBuilder<TransferOrder> builder)
        {
            builder.ToTable("TransferOrders");

            builder.HasKey(x => x.TransferId);

            builder.Property(e => e.TransferDate)
                   .IsRequired();

            builder.Property(e => e.Status)
                   .HasConversion(x => x.ToString(), x => (TransferStatus)Enum.Parse(typeof(TransferStatus), x));

            builder.Property(e => e.Note)
                   .HasMaxLength(500);

            // NoAction on every FK: TransferOrder has two FKs each to Warehouse and Employee
            // (from/to, requested/received), and SQL Server rejects cascading through multiple
            // paths to the same table. Keeping transfer history around even if a warehouse or
            // employee record were later removed is also the safer default for audit data.
            builder.HasOne(x => x.FromWarehouse)
                   .WithMany()
                   .HasForeignKey(x => x.FromWarehouseId)
                   .IsRequired()
                   .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(x => x.ToWarehouse)
                   .WithMany()
                   .HasForeignKey(x => x.ToWarehouseId)
                   .IsRequired()
                   .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(x => x.RequestedByEmployee)
                   .WithMany()
                   .HasForeignKey(x => x.RequestedByEmployeeId)
                   .IsRequired()
                   .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(x => x.ReceivedByEmployee)
                   .WithMany()
                   .HasForeignKey(x => x.ReceivedByEmployeeId)
                   .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
