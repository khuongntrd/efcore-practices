namespace EfPractices.Web.Endpoints;

using System.ComponentModel.DataAnnotations;

internal static class Validation
{
    /// <summary>Runs DataAnnotations on a DTO and returns a 400 ProblemDetails result when invalid.</summary>
    public static IResult? Validate<T>(T dto) where T : notnull
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true)) return null;
        var errors = results
            .SelectMany(r => r.MemberNames.DefaultIfEmpty("").Select(m => (m, r.ErrorMessage ?? "invalid")))
            .GroupBy(x => x.m).ToDictionary(g => g.Key, g => g.Select(x => x.Item2).ToArray());
        return Results.ValidationProblem(errors);
    }
}
