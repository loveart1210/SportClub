using SportClub.Backend.Models;

namespace SportClub.Backend.Dtos;

public class PackageResponse
{
    public int PackageId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public PackageType PackageTypeEnum { get; set; }
    public string PackageType { get; set; } = string.Empty;
    public int? PTId { get; set; }
    public string? PtName { get; set; }
    public decimal PackagePrice { get; set; }
    public int TrainingDays { get; set; }
    public PackageStatus StatusEnum { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreatePackageRequest
{
    public string PackageName { get; set; } = string.Empty;
    public PackageType PackageType { get; set; } = PackageType.Independent;
    public int? PTId { get; set; }
    public decimal PackagePrice { get; set; }
    public int TrainingDays { get; set; }
    public PackageStatus Status { get; set; } = PackageStatus.OnSale;
}

public class UpdatePackageRequest
{
    public string PackageName { get; set; } = string.Empty;
    public PackageType PackageType { get; set; }
    public int? PTId { get; set; }
    public decimal PackagePrice { get; set; }
    public int TrainingDays { get; set; }
    public PackageStatus Status { get; set; }
}
