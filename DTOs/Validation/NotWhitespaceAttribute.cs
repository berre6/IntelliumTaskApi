using System.ComponentModel.DataAnnotations;

namespace IntelliumTaskApi.DTOs.Validation;

public class NotWhitespaceAttribute : ValidationAttribute
{
    public NotWhitespaceAttribute()
    {
        ErrorMessage = "The title cannot be empty or contain only whitespace.";
    }

    public override bool IsValid(object? value)
    {
        if (value is not string text)
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(text);
    }
}