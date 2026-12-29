using Homewatch.Contracts.Constants;
using MudBlazor;
using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Models
{
    public class VentFanGroupModel : IValidatableObject
    {
        private const double _minimumTemperatureDifferenceCelsius = 1;
        private const int _temperatureDecimalPlaces = 2;

        public Guid Id { get; set; }

        [Required(ErrorMessage = "Enter a name.")]
        [StringLength(50, MinimumLength = 1, ErrorMessage = "The name must be between 1 and 50 characters.")]
        [Label("Name")]
        public string Name { get; set; } = string.Empty;

        [Range(-10.0, 60.0, ErrorMessage = "The start temperature must be between -10 and 60 degrees.")]
        [Label("Start temperature")]
        public double StartTemperatureCelsius { get; set; } = VentFanGroupDefaults.StartTemperatureCelsius;

        [Range(-10.0, 60.0, ErrorMessage = "The stop temperature must be between -10 and 60 degrees.")]
        [Label("Stop temperature")]
        public double StopTemperatureCelsius { get; set; } = VentFanGroupDefaults.StopTemperatureCelsius;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Math.Round(StartTemperatureCelsius - StopTemperatureCelsius, _temperatureDecimalPlaces) < _minimumTemperatureDifferenceCelsius)
            {
                yield return new ValidationResult("The start temperature must be at least 1 degree above the stop temperature.");
            }
        }
    }
}
