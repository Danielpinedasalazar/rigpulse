using System.ComponentModel.DataAnnotations; // Required, StringLength and Range.

namespace RigPulse.Core.Dtos;

// The JSON question field becomes this string.
// chat model.
// The [ ] are attributes: rules attached to a property.
// Required rejects missing, empty or blank text. StringLength sets the maximum.
public record AskRequest([Required, StringLength(500)] string Question);
