using System;

namespace DuplicationPluginInjectorPlugin
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class RegisterDuplicationExtensionAttribute : Attribute
    {
    }
}
