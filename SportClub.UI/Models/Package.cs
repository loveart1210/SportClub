using System;

namespace SportClub.UI.Models
{
    public class Package
    {
        public int PackageId { get; set; }
        public string PackageName { get; set; } = string.Empty;
        public PackageType PackageType { get; set; }

        public int? PTId { get; set; }
        public PT? PT { get; set; }

        public decimal PackagePrice { get; set; }
        public int TrainingDays { get; set; }
        public PackageStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}

