using Hubee.Validation.Sdk.Core.Factories;
using Hubee.Validation.Sdk.Core.Interfaces;
using Hubee.Validation.Sdk.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hubee.Validation.Sdk.Core.Extensions
{
    public static class Extensions
    {
        public static IValidatableSchema ValidateSchema(this IValidatableSchema validatable)
        {
            return Validate(validatable);
        }

        private static IValidatableSchema Validate(IValidatableSchema validatable)
        {
            var properties = validatable.GetType().GetProperties();

            if (!properties.Any() || (validatable.GetSchemaRules() is null) || !validatable.ChangedHashCode())
                return validatable;

            var rules = validatable.GetSchemaRules();
            var describedValidations = rules.GetType().GetProperties();

            var validationResult = new ValidationResult();


            var validations = new List<Action>();

            foreach (var validation in describedValidations)
            {
                validations.AddRange(ValidationFactory.CreateByPropertyName(validatable,
                                                                  properties,
                                                                  validation.Name,
                                                                  validation.GetValue(rules)?.ToString().Split('|'),
                                                                  validationResult));
            }

            validations.ForEach(validate => validate());

            validatable.ValidationResult = validationResult;
            validatable.SetHashCode();

            return validatable;
        }
    }
}