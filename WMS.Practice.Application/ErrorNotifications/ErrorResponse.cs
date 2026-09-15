namespace WMS.Practice.Application.ErrorNotifications
{
    public class ErrorResponse
    {
        public string Code { get; set; }
        public string Message { get; set; }
        public object Detail { get; set; }

        public ErrorResponse(string errorCode, string message, object detail)
        {
            Code = errorCode;
            Message = message;
            Detail = detail;
        }

        public ErrorResponse(Exception ex)
        {
            Code = "Unexpected";
            Message = ex.Message;
            var innerMessage = ex.InnerException?.Message;
            if (!string.IsNullOrEmpty(innerMessage))
            {
                Detail = innerMessage;
            }
            else
            {
                Detail = "";
            }
        }

        public ErrorResponse(DuplicateRecordException ex)
        {
            Code = $"RecordDuplication.{ex.EntityType}";
            Message = $"The entity of type '{ex.EntityType}' with ID '{ex.EntityId}' already exists";
            Detail = new DuplicatedRecordErrorDetail(ex.EntityType, ex.EntityId);
        }

        public ErrorResponse(EntityNotFoundException ex)
        {
            Code = $"NotFound.{ex.EntityType}";
            Message = $"The entity of type {ex.EntityType} with ID {ex.EntityId} not found.";
            Detail = new EntityNotFoundErrorDetail(ex.EntityType, ex.EntityId);
        }

        public ErrorResponse(InvalidProductIssueQuantityException ex)
        {
            Code = "InvalidProductQuantity";
            Message = "The quantity of ProductIssue cannot be greater than that of ProductInventory";
            Detail = new InvalidProductIssueQuantityErrorDetail(ex.ItemId, ex.Unit, ex.PurchaseOrderNumber, ex.ProductInventoryQuantity,
                ex.ProductIssueQuantity);
        }

        public ErrorResponse(LocationCapacityExceededException ex)
        {
            Code = "LocationCapacityExceeded";
            Message = $"Location {ex.LocationId} would reach {ex.ResultingRate:F2}% storage rate after adding this sublot, exceeding 100% capacity.";
            Detail = new LocationCapacityExceededErrorDetail(ex.LocationId, ex.MaxVolume, ex.CurrentUsedVolume, ex.IncomingVolume, ex.ResultingRate);
        }

        public ErrorResponse(ExportedItemLotException ex)
        {
            Code = $"ExportedItemLot.{ex.ItemLotId}";
            Message = $"Itemlot with ID {ex.ItemLotId} is exported";
            Detail = new ExportedItemLotErrorDetail(ex.ItemLotId);
        }

        public ErrorResponse(InvalidCredentialsException ex)
        {
            Code = "InvalidCredentials";
            Message = ex.Message;
            Detail = "";
        }

        public ErrorResponse(InvalidRefreshTokenException ex)
        {
            Code = "InvalidRefreshToken";
            Message = ex.Message;
            Detail = "";
        }

        public ErrorResponse(IdentityOperationException ex)
        {
            Code = "IdentityOperationFailed";
            Message = ex.Message;
            Detail = ex.Errors;
        }

        public ErrorResponse(SameWarehouseTransferException ex)
        {
            Code = "SameWarehouseTransfer";
            Message = ex.Message;
            Detail = new SameWarehouseTransferErrorDetail(ex.WarehouseId);
        }

        public ErrorResponse(InsufficientQuantityException ex)
        {
            Code = "InsufficientQuantity";
            Message = ex.Message;
            Detail = new InsufficientQuantityErrorDetail(ex.MaterialSubLotId, ex.Requested, ex.Available);
        }

        public ErrorResponse(InvalidTransferStatusException ex)
        {
            Code = "InvalidTransferStatus";
            Message = ex.Message;
            Detail = new InvalidTransferStatusErrorDetail(ex.TransferId, ex.CurrentStatus, ex.ExpectedStatus);
        }

        public ErrorResponse(IncompleteArrivalPlacementException ex)
        {
            Code = "IncompleteArrivalPlacement";
            Message = ex.Message;
            Detail = new IncompleteArrivalPlacementErrorDetail(ex.MissingTransferSubLotIds);
        }
    }
}
