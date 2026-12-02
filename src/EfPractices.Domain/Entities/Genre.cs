namespace EfPractices.Domain.Entities;

/// <summary>Practice 12: stored as text ("Fantasy") instead of an int via a value converter.</summary>
public enum Genre
{
    Unknown = 0,
    Fiction,
    Fantasy,
    Science,
    Programming,
    History
}
