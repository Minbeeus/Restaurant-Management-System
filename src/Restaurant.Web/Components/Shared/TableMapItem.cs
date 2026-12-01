using Restaurant.Application.DTOs;

namespace Restaurant.Web.Components.Shared;

public class TableMapItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int AreaId { get; set; }
    public string AreaName { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int Status { get; set; } // TableStatus enum (0: Available, 1: Occupied, 2: Serving, 3: Billing, 4: Paid)
    public string StatusName { get; set; } = string.Empty;
    public int? CurrentOrderId { get; set; }
    public string? CurrentOrderCode { get; set; }
    public decimal TotalAmount { get; set; }
    public double PositionX { get; set; }
    public double PositionY { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int Shape { get; set; } // 0: Round, 1: Square, 2: Rectangle
    public int Rotation { get; set; }
    public bool IsActive { get; set; } = true;
    public object? RawData { get; set; }

    // Fallback standard positions if table is misplaced
    public static readonly Dictionary<string, (double X, double Y, double W, double H)> StandardPositions = new()
    {
        // KHU A: Sảnh Chính
        ["A01"] = (390, 135, 65, 65),
        ["A02"] = (495, 135, 65, 65),
        ["A03"] = (600, 135, 65, 65),
        ["A04"] = (705, 135, 65, 65),
        ["A05"] = (390, 225, 65, 65),
        ["A06"] = (495, 225, 65, 65),
        ["A07"] = (600, 225, 65, 65),
        ["A08"] = (705, 225, 65, 65),

        // KHU B: Sofa Gia Đình
        ["B01"] = (410, 375, 65, 65),
        ["B02"] = (510, 375, 65, 65),
        ["B03"] = (610, 375, 65, 65),
        ["B04"] = (710, 375, 65, 65),
        ["B05"] = (410, 465, 65, 65),
        ["B06"] = (510, 465, 65, 65),
        ["B07"] = (610, 465, 65, 65),
        ["B08"] = (710, 465, 65, 65),

        // KHU C: VIP Phòng Lạnh
        ["C01"] = (930, 320, 60, 60),
        ["C02"] = (1030, 320, 60, 60),
        ["C03"] = (930, 410, 60, 60),
        ["C04"] = (1030, 410, 60, 60),
        ["C05"] = (930, 500, 60, 60),
        ["C06"] = (1030, 500, 60, 60),

        // KHU D: Sân Vườn Ngoài Trời
        ["D01"] = (315, 565, 55, 55),
        ["D02"] = (390, 565, 55, 55),
        ["D03"] = (465, 565, 55, 55),
        ["D04"] = (540, 565, 55, 55),
        ["D05"] = (615, 565, 55, 55),
        ["D06"] = (690, 565, 55, 55),
        ["D07"] = (765, 565, 55, 55),
        ["D08"] = (840, 565, 55, 55)
    };

    public (double X, double Y, double W, double H) GetCoordinates()
    {
        var rawX = PositionX;
        var rawY = PositionY;
        var baseW = (double)(Width > 0 ? Width : 60);
        var baseH = (double)(Height > 0 ? Height : 60);

        bool isMisplaced = (rawY < 70 || rawX < 90 || rawX > 1180 || rawY > 660);
        if (!isMisplaced && Name.StartsWith("B") && rawY < 300) isMisplaced = true;
        if (!isMisplaced && Name.StartsWith("C") && (rawY < 270 || rawX < 850)) isMisplaced = true;
        if (!isMisplaced && Name.StartsWith("D") && rawY < 500) isMisplaced = true;

        if (isMisplaced && StandardPositions.TryGetValue(Name, out var std))
        {
            rawX = std.X;
            rawY = std.Y;
            baseW = std.W;
            baseH = std.H;
        }
        else if (StandardPositions.TryGetValue(Name, out var stdPos))
        {
            if (baseW < stdPos.W) baseW = stdPos.W;
            if (baseH < stdPos.H) baseH = stdPos.H;
        }

        return (rawX, rawY, baseW, baseH);
    }

    public static TableMapItem FromTableDto(TableDto dto)
    {
        return new TableMapItem
        {
            Id = dto.Id,
            Name = dto.Name,
            AreaId = dto.AreaId,
            AreaName = dto.AreaName,
            Capacity = dto.Capacity,
            Status = dto.Status,
            PositionX = dto.PositionX,
            PositionY = dto.PositionY,
            Width = dto.Width,
            Height = dto.Height,
            Shape = dto.Shape,
            Rotation = dto.Rotation,
            IsActive = dto.IsActive,
            RawData = dto
        };
    }

    public static TableMapItem FromOverviewDto(TableStatusOverviewDto dto)
    {
        return new TableMapItem
        {
            Id = dto.TableId,
            Name = dto.TableName,
            AreaId = dto.AreaId,
            AreaName = dto.AreaName,
            Capacity = dto.Capacity,
            Status = dto.Status,
            StatusName = dto.StatusName,
            CurrentOrderId = dto.CurrentOrderId,
            CurrentOrderCode = dto.CurrentOrderCode,
            TotalAmount = dto.TotalAmount,
            PositionX = dto.PositionX,
            PositionY = dto.PositionY,
            Width = dto.Width,
            Height = dto.Height,
            Shape = dto.Shape,
            IsActive = true,
            RawData = dto
        };
    }
}
