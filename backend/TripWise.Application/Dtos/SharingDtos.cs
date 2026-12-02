using System.ComponentModel.DataAnnotations;
using TripWise.Domain;

namespace TripWise.Application.Dtos;

public class TripAccessDto
{
    public TripRole Role { get; set; }
}

public class TripMemberDto
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public TripRole Role { get; set; }
    public bool IsYou { get; set; }
}

public class MemberRoleDto
{
    [Required]
    [EnumDataType(typeof(TripRole))]
    public TripRole? Role { get; set; }
}

public class InviteDto
{
    public string Token { get; set; } = string.Empty;
    public TripRole Role { get; set; }
}

public class InvitePreviewDto
{
    public Guid TripId { get; set; }
    public string TripName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public TripRole Role { get; set; }
}

public class JoinedTripDto
{
    public Guid TripId { get; set; }
    public TripRole Role { get; set; }
}
