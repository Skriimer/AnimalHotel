namespace AnimalHotel.Data;

public sealed class CurrentUser
{
    public int Id { get; set; }
    public string Login { get; set; }
    public string Role { get; set; }
    public bool MustChangePassword { get; set; }

    public bool IsAdmin => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);
    public string RoleName => IsAdmin ? "Администратор" : "Сотрудник";
}

public sealed class PlacementInfo
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int RoomId { get; set; }
    public string AnimalName { get; set; }
    public string OwnerName { get; set; }
    public string RoomName { get; set; }
    public DateTime PlannedCheckIn { get; set; }
    public DateTime PlannedCheckOut { get; set; }
    public DateTime? ActualCheckIn { get; set; }
    public DateTime? ActualCheckOut { get; set; }
    public decimal PricePerDay { get; set; }
    public decimal? TotalAmount { get; set; }
    public string Status { get; set; }
    public bool IsPaid { get; set; }
    public DateTime? PaidDate { get; set; }
}

public sealed class LookupItem
{
    public int Id { get; set; }
    public string Text { get; set; }
    public decimal Price { get; set; }

    public override string ToString() => Text;
}

