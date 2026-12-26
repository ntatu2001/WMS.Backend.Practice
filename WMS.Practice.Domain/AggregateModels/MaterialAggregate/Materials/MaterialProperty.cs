namespace WMS.Practice.Domain.AggregateModels.MaterialAggregate
{
    public class MaterialProperty : Entity, IAggregateModel
    {
        public string PropertyId { get; set; }
        public string PropertyName { get; set; }
        public string PropertyValue { get; set; }
        public UnitOfMeasure UnitOfMeasure { get; set; }
        public string MaterialId { get; set; }
        public Material Material { get; set; } = null!;
        public MaterialProperty(string propertyId, string propertyName, string propertyValue, UnitOfMeasure unitOfMeasure, string materialId)
        {
            PropertyId = propertyId;
            PropertyName = propertyName;
            PropertyValue = propertyValue;
            UnitOfMeasure = unitOfMeasure;
            MaterialId = materialId;
        }

        public void UpdatePropertyValue(string? propertyValue)
        {
            PropertyValue = propertyValue ?? PropertyValue;
        }

        public void Update(string? propertyName, string? propertyValue, UnitOfMeasure? unitOfMeasure)
        {
            PropertyName = propertyName ?? PropertyName;
            PropertyValue = propertyValue ?? PropertyValue;
            UnitOfMeasure = unitOfMeasure ?? UnitOfMeasure;
        }
    }
}
