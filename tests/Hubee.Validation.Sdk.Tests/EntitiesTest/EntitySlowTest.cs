using Hubee.Validation.Sdk.Core.Models;
using System.Threading;

namespace Hubee.Validation.Sdk.Tests.EntitiesTest
{
    // Its property getter blocks until released, like a getter that reads a slow resource.
    public class EntitySlowTest : ValidatableSchema
    {
        private readonly string _name;
        private readonly ManualResetEventSlim _reading;
        private readonly ManualResetEventSlim _release;

        public EntitySlowTest(string name, ManualResetEventSlim reading, ManualResetEventSlim release)
        {
            _name = name;
            _reading = reading;
            _release = release;
        }

        public string Name
        {
            get
            {
                _reading.Set();
                _release.Wait();
                return _name;
            }
        }

        public override object GetSchemaRules()
        {
            return new
            {
                Name = "required"
            };
        }
    }
}
