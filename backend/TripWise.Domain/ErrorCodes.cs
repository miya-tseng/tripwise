namespace TripWise.Domain;

public static class ErrorCodes
{
    public const string BusinessRuleViolation = "businessRuleViolation";
    public const string ValidationFailed = "validationFailed";
    public const string UnexpectedError = "unexpectedError";
    public const string RequestFailed = "requestFailed";
    public const string TooManyRequests = "tooManyRequests";
    public const string ExternalServiceUnavailable = "externalServiceUnavailable";

    public const string TripNotFound = "tripNotFound";
    public const string TripReadOnly = "tripReadOnly";
    public const string TripOwnerOnly = "tripOwnerOnly";
    public const string UnknownTripRole = "unknownTripRole";
    public const string MemberNotFound = "memberNotFound";
    public const string InviteNotFound = "inviteNotFound";
    public const string NotSignedIn = "notSignedIn";
    public const string InvalidCredentials = "invalidCredentials";
    public const string EmailTaken = "emailTaken";
    public const string WeakPassword = "weakPassword";
    public const string InvalidResetLink = "invalidResetLink";
    public const string TripNameRequired = "tripNameRequired";
    public const string TripNameTooLong = "tripNameTooLong";
    public const string TripTooLong = "tripTooLong";
    public const string TripDatesConflict = "tripDatesConflict";
    public const string StayOutsideNewDates = "stayOutsideNewDates";
    public const string InvalidDateRange = "invalidDateRange";

    public const string ActivityNotFound = "activityNotFound";
    public const string ActivityNameRequired = "activityNameRequired";
    public const string ActivityNameTooLong = "activityNameTooLong";
    public const string ActivityOutsideTrip = "activityOutsideTrip";
    public const string ActivityOverlap = "activityOverlap";
    public const string ActivityAlreadyHasPlace = "activityAlreadyHasPlace";
    public const string ActivityNotOnDay = "activityNotOnDay";
    public const string ActivityPastMidnight = "activityPastMidnight";
    public const string InvalidTimeSlot = "invalidTimeSlot";
    public const string DayOutsideTrip = "dayOutsideTrip";
    public const string UnknownActivityCategory = "unknownActivityCategory";
    public const string UnknownBookingStatus = "unknownBookingStatus";
    public const string UnknownTravelMode = "unknownTravelMode";
    public const string NotesTooLong = "notesTooLong";
    public const string ConfirmationCodeTooLong = "confirmationCodeTooLong";
    public const string InvalidLink = "invalidLink";
    public const string BookingNotNeeded = "bookingNotNeeded";

    public const string StayNotFound = "stayNotFound";
    public const string StayNameRequired = "stayNameRequired";
    public const string StayOutsideTrip = "stayOutsideTrip";
    public const string StayOverlap = "stayOverlap";
    public const string InvalidStayDates = "invalidStayDates";

    public const string PlaceNotFound = "placeNotFound";
    public const string PlaceRequired = "placeRequired";
    public const string PlaceIdRequired = "placeIdRequired";
    public const string PlaceIdTooLong = "placeIdTooLong";
    public const string PlaceNameRequired = "placeNameRequired";
    public const string PlaceNameTooLong = "placeNameTooLong";
    public const string PlaceAddressTooLong = "placeAddressTooLong";
    public const string InvalidLatitude = "invalidLatitude";
    public const string InvalidLongitude = "invalidLongitude";
    public const string InvalidGoogleMapsLink = "invalidGoogleMapsLink";
    public const string SearchTextTooLong = "searchTextTooLong";
    public const string PlaceSearchUnavailable = "placeSearchUnavailable";

    public const string AmountNegative = "amountNegative";
    public const string AmountTooLarge = "amountTooLarge";
    public const string AmountTooManyDecimals = "amountTooManyDecimals";
    public const string InvalidCurrency = "invalidCurrency";
    public const string CurrencyMismatch = "currencyMismatch";
    public const string UnsupportedCurrency = "unsupportedCurrency";

    public const string ChecklistItemNotFound = "checklistItemNotFound";
    public const string ChecklistItemTextRequired = "checklistItemTextRequired";
    public const string ChecklistItemTextTooLong = "checklistItemTextTooLong";
    public const string UnknownChecklistSection = "unknownChecklistSection";
    public const string InvalidChecklistOrder = "invalidChecklistOrder";

    public const string UnknownAlternativeReason = "unknownAlternativeReason";
    public const string ActivityLocationUnknown = "activityLocationUnknown";
    public const string SuggestionsNeedPlace = "suggestionsNeedPlace";
    public const string SuggestionsUnavailable = "suggestionsUnavailable";

    public const string PlannerLimitReached = "plannerLimitReached";
    public const string PlannerUnavailable = "plannerUnavailable";
    public const string PlannerMessageRequired = "plannerMessageRequired";
    public const string PlannerMessageTooLong = "plannerMessageTooLong";
    public const string ConversationTooLong = "conversationTooLong";
    public const string ConversationMessageTooLong = "conversationMessageTooLong";
    public const string UnknownMessageRole = "unknownMessageRole";
    public const string NoChangesToApply = "noChangesToApply";
    public const string NoTripToCreate = "noTripToCreate";
    public const string PlanTooManyChanges = "planTooManyChanges";
    public const string UnknownPlanChange = "unknownPlanChange";
    public const string NotATripActivity = "notATripActivity";
}
