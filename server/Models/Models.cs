namespace ShipmentAPI.Models
{
    public class Parcel
    {
        public string IdPRC { get; set; } = string.Empty;
        public string IdSHP { get; set; } = string.Empty;
        public int ParcelNo { get; set; }
        public double ParcelWeight { get; set; }
        public string? OrderNo { get; set; }
        public List<string> OrderLines { get; set; } = new List<string>();
    }

    public class Shipment
    {
        public string IdSHP { get; set; } = string.Empty;
        public int ParcelCount { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string CodeCar { get; set; } = string.Empty;
        public string CodeSen { get; set; } = string.Empty;
        public string OrderNo { get; set; } = string.Empty;
        public List<string> OrderLines { get; set; } = new List<string>();
        public List<Parcel> Parcels { get; set; } = new List<Parcel>();
    }

    public class CreateShipmentDto
    {
        public DateTime? CreatedDate { get; set; }
        public string CodeCar { get; set; } = string.Empty;
        public string CodeSen { get; set; } = string.Empty;
        public string OrderNo { get; set; } = string.Empty;
        public List<string> OrderLines { get; set; } = new List<string>();
    }

    public class UpdateShipmentDto
    {
        public DateTime? CreatedDate { get; set; }
        public string? CodeCar { get; set; }
        public string? CodeSen { get; set; }
        public List<string>? OrderLines { get; set; }
    }

    public class ShipmentResponseDto
    {
        public string OrderNo { get; set; } = string.Empty;
        public int ParcelCount { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string CodeCar { get; set; } = string.Empty;
        public string CodeSen { get; set; } = string.Empty;
        public List<string> OrderLines { get; set; } = new List<string>();
        public List<ParcelResponseDto> Parcels { get; set; } = new List<ParcelResponseDto>();
    }

    public class CreateParcelDto
    {
        public string OrderNo { get; set; } = string.Empty;
        public double ParcelWeight { get; set; }
        public List<string> OrderLines { get; set; } = new List<string>();
    }

    public class UpdateParcelDto
    {
        public double? ParcelWeight { get; set; }
        public List<string>? OrderLines { get; set; }
    }

    public class ParcelResponseDto
    {
        public int ParcelNo { get; set; }
        public double ParcelWeight { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public List<string> OrderLines { get; set; } = new List<string>();
    }

    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
    }
}