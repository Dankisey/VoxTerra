using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace VoxTerra.ReplicationGenerator
{
    internal sealed class ComponentCodecPlanner
    {
        private const string COMPONENT_SUFFIX = "Component";
        private const string GAME_ATTRIBUTE = "GameAttribute";
        private const string UNIQUE_ATTRIBUTE = "Entitas.CodeGeneration.Attributes.UniqueAttribute";
        private const string MATHEMATICS_NAMESPACE = "Unity.Mathematics";
        private const string COMPONENT_ACCESS = "replicated.";
        private const string LOOKUP_TYPE = "GameComponentsLookup";

        private readonly ReplicationDiagnostics _diagnostics;
        private readonly PrimitiveCodecFinder _primitives;
        private readonly Compilation _compilation;
        private readonly INamedTypeSymbol _component;
        private readonly Location _componentLocation;
        private readonly Dictionary<ITypeSymbol, int> _structLengths = new Dictionary<ITypeSymbol, int>(SymbolEqualityComparer.Default);

        private ComponentCodecPlan _plan;

        public ComponentCodecPlanner(
            Compilation compilation,
            INamedTypeSymbol component,
            ReplicationDiagnostics diagnostics,
            PrimitiveCodecFinder primitives
        )
        {
            _diagnostics = diagnostics;
            _primitives = primitives;
            _compilation = compilation;
            _component = component;
            _componentLocation = component.Locations.FirstOrDefault() ?? Location.None;
        }

        public ComponentCodecPlan Plan()
        {
            string componentType = _component.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            _plan = new ComponentCodecPlan(componentType, LookupNameOf(_component.Name));

            if (HasAttribute(_component, UNIQUE_ATTRIBUTE))
                Report(_diagnostics.UniqueComponent, _componentLocation, _component.Name);

            if (HasAttribute(_component, GAME_ATTRIBUTE) == false)
                Report(_diagnostics.NotGameComponent, _componentLocation, _component.Name);
            else if (IsInLookup(_plan.LookupName) == false)
                WaitForLookup();

            AddFields(_component, COMPONENT_ACCESS, _component.Name, _plan.Body, isInsideOwner: false);

            return _plan;
        }

        // Jenny reads the compiled Shared DLL, so a missing lookup entry must not block compilation.
        private void WaitForLookup()
        {
            _plan.IsWaitingForLookup = true;
            _plan.Diagnostics.Add(new DiagnosticInfo(_diagnostics.NotInLookupYet, _componentLocation, _component.Name));
        }

        private bool IsInLookup(string lookupName)
        {
            INamedTypeSymbol lookup = _compilation.GetTypeByMetadataName(LOOKUP_TYPE);

            return lookup != null && lookup.GetMembers(lookupName).Length > 0;
        }

        private string LookupNameOf(string className)
        {
            bool hasSuffix = className.EndsWith(COMPONENT_SUFFIX) && className.Length > COMPONENT_SUFFIX.Length;

            return hasSuffix ? className.Substring(0, className.Length - COMPONENT_SUFFIX.Length) : className;
        }

        private void AddFields(INamedTypeSymbol owner, string accessPrefix, string path, CodecBody body, bool isInsideOwner)
        {
            foreach (IFieldSymbol field in InstanceFieldsOf(owner))
            {
                Location location = LocationOf(field);

                if (field.AssociatedSymbol is IPropertySymbol property)
                {
                    Report(_diagnostics.AutoProperty, location, path + "." + property.Name);

                    continue;
                }

                string fieldPath = path + "." + field.Name;

                if (field.IsReadOnly)
                {
                    Report(_diagnostics.ReadOnlyField, location, fieldPath);

                    continue;
                }

                bool isVisible = isInsideOwner || field.DeclaredAccessibility == Accessibility.Public;

                if (isVisible == false)
                {
                    Report(_diagnostics.HiddenComponentField, location, fieldPath);

                    continue;
                }

                string access = accessPrefix + field.Name;

                if (field.IsFixedSizeBuffer)
                    AddFixedBuffer(field, access, fieldPath, location, body);
                else
                    AddValue(field.Type, access, fieldPath, location, body);
            }
        }

        private void AddValue(ITypeSymbol type, string access, string path, Location location, CodecBody body)
        {
            if (_primitives.TryGet(type.SpecialType, out PrimitiveCodec primitive))
            {
                AddPrimitive(primitive, access, access, body);

                return;
            }

            bool isEnum = type.TypeKind == TypeKind.Enum && type is INamedTypeSymbol;

            if (isEnum)
            {
                AddEnum((INamedTypeSymbol)type, access, path, location, body);

                return;
            }

            bool isPlainStruct = type.TypeKind == TypeKind.Struct
                && type is INamedTypeSymbol named
                && named.IsGenericType == false
                && type.SpecialType == SpecialType.None;

            if (isPlainStruct)
            {
                AddStruct((INamedTypeSymbol)type, access, path, location, body);

                return;
            }

            Report(_diagnostics.UnsupportedType, location, path, type.ToDisplayString());
        }

        private void AddEnum(INamedTypeSymbol type, string access, string path, Location location, CodecBody body)
        {
            INamedTypeSymbol underlying = type.EnumUnderlyingType;

            if (underlying == null || _primitives.TryGet(underlying.SpecialType, out PrimitiveCodec number) == false)
            {
                Report(_diagnostics.UnsupportedType, location, path, type.ToDisplayString());

                return;
            }

            string enumType = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string numberValue = "(" + underlying.ToDisplayString() + ")" + access;
            body.WriteLines.Add(string.Format(number.WriteFormat, numberValue));
            body.ReadLines.Add(access + " = (" + enumType + ")" + number.Read + ";");
            body.Length += number.Length;
        }

        private void AddPrimitive(PrimitiveCodec primitive, string writtenValue, string access, CodecBody body)
        {
            body.WriteLines.Add(string.Format(primitive.WriteFormat, writtenValue));
            body.ReadLines.Add(access + " = " + primitive.Read + ";");
            body.Length += primitive.Length;
        }

        private void AddStruct(INamedTypeSymbol type, string access, string path, Location location, CodecBody body)
        {
            bool isOwnType = SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, _compilation.Assembly);

            if (isOwnType == false)
            {
                AddForeignStruct(type, access, path, location, body);

                return;
            }

            if (WritesItself(type) == false)
            {
                AddFields(type, access + ".", path, body, isInsideOwner: false);

                return;
            }

            if (IsPartial(type) == false)
            {
                Report(_diagnostics.StructNotPartial, location, path, type.ToDisplayString());

                return;
            }

            if (type.ContainingType != null)
            {
                Report(_diagnostics.NestedStruct, location, path, type.ToDisplayString());

                return;
            }

            body.WriteLines.Add(access + ".WriteReplicated(writer);");
            body.ReadLines.Add(access + ".ReadReplicated(reader);");
            body.Length += LengthOfSelfWritingStruct(type, path);
        }

        // Foreign metadata can hide fields; only Unity.Mathematics has a trusted public layout.
        private void AddForeignStruct(INamedTypeSymbol type, string access, string path, Location location, CodecBody body)
        {
            string namespaceName = type.ContainingNamespace.ToDisplayString();

            if (namespaceName != MATHEMATICS_NAMESPACE)
            {
                Report(_diagnostics.ForeignStruct, location, path, type.ToDisplayString());

                return;
            }

            AddFields(type, access + ".", path, body, isInsideOwner: false);
        }

        private int LengthOfSelfWritingStruct(INamedTypeSymbol type, string path)
        {
            if (_structLengths.TryGetValue(type, out int known))
                return known;

            string namespaceName = type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString();
            StructCodecPlan structPlan = new StructCodecPlan(type.ToDisplayString(), namespaceName, type.Name);
            structPlan.HasFixedBuffers = InstanceFieldsOf(type).Any(field => field.IsFixedSizeBuffer);
            AddFields(type, string.Empty, path, structPlan.Body, isInsideOwner: true);
            _plan.Structs.Add(structPlan);
            _structLengths.Add(type, structPlan.Body.Length);

            return structPlan.Body.Length;
        }

        private void AddFixedBuffer(IFieldSymbol field, string access, string path, Location location, CodecBody body)
        {
            ITypeSymbol element = ((IPointerTypeSymbol)field.Type).PointedAtType;

            if (_primitives.TryGetBlockElementSize(element.SpecialType, out int elementSize) == false)
            {
                Report(_diagnostics.UnsupportedType, location, path, element.ToDisplayString() + "[]");

                return;
            }

            int size = elementSize * field.FixedSize;
            string pointer = element.ToDisplayString() + "*";
            AddPinned(body.WriteLines, pointer, access, "writer.WriteBytes((global::System.IntPtr)start, " + size + ");");
            AddPinned(body.ReadLines, pointer, access, "reader.ReadBytes((global::System.IntPtr)start, " + size + ");");
            body.Length += size;
        }

        private void AddPinned(List<string> lines, string pointer, string access, string statement)
        {
            lines.Add("fixed (" + pointer + " start = " + access + ")");
            lines.Add("{");
            lines.Add("    " + statement);
            lines.Add("}");
        }

        private bool WritesItself(INamedTypeSymbol type)
        {
            foreach (IFieldSymbol field in InstanceFieldsOf(type))
            {
                bool isHidden = field.DeclaredAccessibility != Accessibility.Public;

                if (isHidden || field.IsFixedSizeBuffer)
                    return true;
            }

            return false;
        }

        private bool IsPartial(INamedTypeSymbol type)
        {
            foreach (SyntaxReference reference in type.DeclaringSyntaxReferences)
            {
                bool isPartial = reference.GetSyntax() is TypeDeclarationSyntax declaration
                    && declaration.Modifiers.Any(SyntaxKind.PartialKeyword);

                if (isPartial)
                    return true;
            }

            return false;
        }

        private IEnumerable<IFieldSymbol> InstanceFieldsOf(INamedTypeSymbol type)
        {
            return type.GetMembers()
                .OfType<IFieldSymbol>()
                .Where(field => field.IsStatic == false && field.IsConst == false);
        }

        private bool HasAttribute(INamedTypeSymbol type, string fullName)
        {
            return type.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == fullName);
        }

        private Location LocationOf(IFieldSymbol field)
        {
            Location source = field.Locations.FirstOrDefault(location => location.IsInSource);

            return source ?? _componentLocation;
        }

        private void Report(DiagnosticDescriptor descriptor, Location location, params object[] arguments)
        {
            _plan.Diagnostics.Add(new DiagnosticInfo(descriptor, location, arguments));
        }
    }
}
