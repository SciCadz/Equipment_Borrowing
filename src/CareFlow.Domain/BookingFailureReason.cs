namespace CareFlow.Domain;

/// <summary>Why a booking request was rejected. Mapped to user-facing text by the application layer.</summary>
public enum BookingFailureReason
{
    None = 0,
    PatientNotFound,        // BR-01
    NoServicesSelected,     // BR-02
    TooManyServices,        // BR-02
    DuplicateServices,      // BR-06
    DateInPast,             // BR-03
    ServiceNotFound,        // BR-04 (a selected service does not exist)
    CapacityExceeded,       // BR-05 / BR-08
    PersistenceError        // BR-07 / BR-10 (a database operation failed; nothing was saved)
}
