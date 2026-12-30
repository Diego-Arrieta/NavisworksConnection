#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NavisworksConnection.Client;
using Xunit;

namespace NavisworksConnection.Tests
{
    /// <summary>
    /// Usability architecture tests (plan §9.3): the node surface is tested, not just wished.
    /// A node that lacks documentation, breaks the naming grammar or leaks an untyped
    /// <c>object</c> parameter fails the build here.
    /// </summary>
    public sealed class UsabilityTests
    {
        private static readonly Assembly ClientAssembly = typeof(NavisworksConnection.Client.Session.Session).Assembly;

        private static readonly XDocument ClientDocs = XDocument.Load(
            Path.Combine(AppContext.BaseDirectory, "NavisworksConnection.Client.xml"));

        private static readonly string[] ExpectedF1Nodes =
        {
            "Document.Info",
            "FindItems.ByProperty",
            "Properties.Get",
            "Selection.Current",
            "SelectionSets.Create",
            "SelectionSets.List",
            "Session.Connect",
            "Session.List"
        };

        [Fact]
        public void ExportedNodes_MatchF1Contract()
        {
            string[] actual = ExportedNodes()
                .Select(m => m.DeclaringType!.Name + "." + m.Name)
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(ExpectedF1Nodes.OrderBy(n => n, StringComparer.Ordinal).ToArray(), actual);
        }

        [Fact]
        public void EveryNode_HasDocumentation()
        {
            foreach (MethodInfo method in ExportedNodes())
            {
                string id = MemberId(method);
                XElement? member = ClientDocs.Descendants("member")
                    .FirstOrDefault(m => (string?)m.Attribute("name") == id);

                Assert.True(member != null, "Missing XML documentation for " + id);
                Assert.False(string.IsNullOrWhiteSpace((string?)member!.Element("summary")), "Empty summary for " + id);
                Assert.Contains("Navisworks", member.Element("summary")!.Value);

                XElement? returns = member.Element("returns");
                Assert.True(returns != null, "Missing <returns> for " + id);
                Assert.False(string.IsNullOrWhiteSpace((string?)returns!.Attribute("name")), "Missing <returns name> for " + id);
                Assert.False(string.IsNullOrWhiteSpace(returns.Value), "Empty <returns> text for " + id);

                foreach (ParameterInfo parameter in method.GetParameters())
                {
                    XElement? param = member.Elements("param")
                        .FirstOrDefault(p => (string?)p.Attribute("name") == parameter.Name);
                    Assert.True(param != null, "Missing <param name=\"" + parameter.Name + "\"> for " + id);
                    Assert.False(string.IsNullOrWhiteSpace(param!.Value), "Empty <param> text for " + id + "." + parameter.Name);
                }
            }
        }

        [Fact]
        public void NodeNames_FollowGrammar()
        {
            var grammar = new Regex("^[A-Z][A-Za-z0-9]*\\.[A-Z][A-Za-z0-9]*$");
            foreach (MethodInfo method in ExportedNodes())
            {
                string name = method.DeclaringType!.Name + "." + method.Name;
                Assert.True(grammar.IsMatch(name), "Node name breaks the <Entity>.<Operation> grammar: " + name);
            }
        }

        [Fact]
        public void WriteNodes_HaveReadCounterpart()
        {
            foreach (IGrouping<Type, MethodInfo> typeGroup in ExportedNodes().GroupBy(m => m.DeclaringType!))
            {
                string[] names = typeGroup.Select(m => m.Name).ToArray();
                foreach (string write in new[] { "Create", "Set", "Add", "Update" })
                {
                    if (names.Contains(write))
                    {
                        Assert.True(
                            names.Contains("List") || names.Contains("Get"),
                            typeGroup.Key.Name + "." + write + " has no List/Get counterpart to inspect the current state.");
                    }
                }
            }
        }

        [Fact]
        public void Nodes_HaveNoUntypedObjectParameters()
        {
            foreach (MethodInfo method in ExportedNodes())
            {
                foreach (ParameterInfo parameter in method.GetParameters())
                {
                    Assert.False(
                        parameter.ParameterType == typeof(object),
                        method.DeclaringType!.Name + "." + method.Name + " has an untyped object parameter '" + parameter.Name + "'.");
                }
            }
        }

        [Fact]
        public void Nodes_ReturnAValue()
        {
            foreach (MethodInfo method in ExportedNodes())
            {
                Assert.True(
                    method.ReturnType != typeof(void),
                    method.DeclaringType!.Name + "." + method.Name + " returns void and cannot feed another node.");
            }
        }

        [Fact]
        public void Customization_MapsEveryNodeNamespaceToNavisworksRoot()
        {
            string file = Path.Combine(AppContext.BaseDirectory, "NavisworksConnection.Client_DynamoCustomization.xml");
            Assert.True(File.Exists(file), "Customization XML not found next to the client assembly.");

            // Dynamo resolves customization by assembly file name: {AssemblyFileName}_DynamoCustomization.xml.
            Assert.Equal(ClientAssembly.GetName().Name + "_DynamoCustomization.xml", Path.GetFileName(file));

            XDocument doc = XDocument.Load(file);
            Assert.Equal(ClientAssembly.GetName().Name, doc.Root!.Element("assembly")!.Element("name")!.Value);

            Dictionary<string, string> map = doc.Root.Element("namespaces")!.Elements("namespace")
                .ToDictionary(n => (string)n.Attribute("name")!, n => n.Element("category")!.Value);

            foreach (MethodInfo method in ExportedNodes())
            {
                string ns = method.DeclaringType!.Namespace!;
                Assert.True(map.TryGetValue(ns, out string? category), "Namespace not mapped in customization XML: " + ns);
                Assert.Equal("Navisworks", category);
            }
        }

        [Fact]
        public void SharedTypes_LiveOutsideTheNodeLibraryAssembly()
        {
            // Dynamo lists every public type of a node library assembly in the library browser.
            // Shared types are kept in NavisworksConnection.Client.Model (not in node_libraries) so
            // they never show up as nodes; the node library assembly must only contain node classes.
            Type[] shared =
            {
                typeof(NavisSession),
                typeof(ModelItemRef),
                typeof(PropertyItem),
                typeof(SelectionSetInfo),
                typeof(SelectionSetResult)
            };

            foreach (Type type in shared)
            {
                Assert.NotSame(ClientAssembly, type.Assembly);
                Assert.Equal("NavisworksConnection.Client.Model", type.Assembly.GetName().Name);
            }

            string[] nonNodeTypes = ClientAssembly.GetExportedTypes()
                .Where(t => !ExportedNodes().Any(m => m.DeclaringType == t))
                .Select(t => t.FullName!)
                .ToArray();
            Assert.Empty(nonNodeTypes);
        }

        [Fact]
        public void OptionalParameters_DeclareDefaults()
        {
            foreach (MethodInfo method in ExportedNodes())
            {
                foreach (ParameterInfo parameter in method.GetParameters())
                {
                    if (parameter.IsOptional)
                    {
                        Assert.True(parameter.HasDefaultValue, method.Name + "." + parameter.Name + " is optional without a default value.");
                    }
                }
            }
        }

        private static IEnumerable<MethodInfo> ExportedNodes()
        {
            // Node classes live in area sub-namespaces (NavisworksConnection.Client.Session, ...).
            return ClientAssembly.GetExportedTypes()
                .Where(t => t.Namespace == "NavisworksConnection.Client"
                    || (t.Namespace != null && t.Namespace.StartsWith("NavisworksConnection.Client.", StringComparison.Ordinal)))
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Where(m => !m.IsSpecialName);
        }

        private static string MemberId(MethodInfo method)
        {
            ParameterInfo[] parameters = method.GetParameters();
            string suffix = parameters.Length == 0
                ? ""
                : "(" + string.Join(",", parameters.Select(p => XmlTypeName(p.ParameterType))) + ")";
            return "M:" + method.DeclaringType!.FullName + "." + method.Name + suffix;
        }

        private static string XmlTypeName(Type type)
        {
            if (type.IsGenericType)
            {
                string name = type.GetGenericTypeDefinition().FullName ?? type.Name;
                int tick = name.IndexOf('`');
                if (tick >= 0)
                {
                    name = name.Substring(0, tick);
                }

                return name + "{" + string.Join(",", type.GetGenericArguments().Select(XmlTypeName)) + "}";
            }

            return type.FullName ?? type.Name;
        }
    }
}
