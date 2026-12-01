using System.ComponentModel.DataAnnotations;

namespace TripWise.Application.Dtos;

public enum PlannerRole
{
    User,
    Assistant,
}

public class PlannerMessageDto
{
    public PlannerRole Role { get; set; }

    [Required]
    public string Text { get; set; } = string.Empty;
}

public enum PlannerPage
{
    Home,
    Trips,
    Itinerary,
    Overview,
    Checklist,
}

public class PlanTripDto
{
    public string Name { get; set; } = string.Empty;
    public PlaceDto? Destination { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
}

public class PlanRequestDto
{
    [Required]
    public string Message { get; set; } = string.Empty;

    public List<PlannerMessageDto> History { get; set; } = [];

    public PlannerPage? Page { get; set; }

    [MaxLength(10)]
    public string? Locale { get; set; }

    public PlanTripDto? Trip { get; set; }

    public List<PlanChangeDto> Changes { get; set; } = [];
}

public class PlanReplyDto
{
    public string Message { get; set; } = string.Empty;
    public PlanTripDto? Trip { get; set; }
    public List<PlanChangeDto> Changes { get; set; } = [];
}

public class ApplyPlanDto
{
    public List<PlanChangeDto> Changes { get; set; } = [];
}

public class ApplyNewTripPlanDto
{
    [Required]
    public PlanTripDto? Trip { get; set; }

    public List<PlanChangeDto> Changes { get; set; } = [];
}

public class PlannerConversationDto
{
    public List<PlannerMessageDto> Messages { get; set; } = [];
}
