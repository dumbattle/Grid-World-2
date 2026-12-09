using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Reads and writes a serialized field as edit-file tokens, in the same text that
    /// <c>mapread.py features</c> prints: numbers separated by spaces, enums by name, true or false,
    /// colours as r g b a, and asset references by path, path#Name for a sub-asset such as one sprite
    /// of a sheet, or "none".
    /// </summary>
    public static class FeatureEditValues {
        public const string None = "none";

        static readonly CultureInfo invariant = CultureInfo.InvariantCulture;
        // An object reference field's property type, such as PPtr<$Sprite>.
        static readonly Regex referenceType = new Regex(@"^PPtr<\$?(\w+)>$");

        /// <summary>The property's value as one line of text, or null for a type edits don't support.</summary>
        public static string Describe(SerializedProperty property) {
            switch (property.propertyType) {
                case SerializedPropertyType.Integer:
                    return property.longValue.ToString(invariant);
                case SerializedPropertyType.ArraySize:
                    return property.intValue.ToString(invariant);
                case SerializedPropertyType.Boolean:
                    return property.boolValue ? "true" : "false";
                case SerializedPropertyType.Float:
                    return Format(property.floatValue);
                case SerializedPropertyType.String:
                    return property.stringValue;
                case SerializedPropertyType.Enum:
                    int index = property.enumValueIndex;
                    return index >= 0 && index < property.enumNames.Length ? property.enumNames[index] : property.intValue.ToString(invariant);
                case SerializedPropertyType.Vector2Int:
                    var v2i = property.vector2IntValue;
                    return $"{v2i.x} {v2i.y}";
                case SerializedPropertyType.Vector3Int:
                    var v3i = property.vector3IntValue;
                    return $"{v3i.x} {v3i.y} {v3i.z}";
                case SerializedPropertyType.Vector2:
                    var v2 = property.vector2Value;
                    return $"{Format(v2.x)} {Format(v2.y)}";
                case SerializedPropertyType.Vector3:
                    var v3 = property.vector3Value;
                    return $"{Format(v3.x)} {Format(v3.y)} {Format(v3.z)}";
                case SerializedPropertyType.RectInt:
                    var ri = property.rectIntValue;
                    return $"{ri.x} {ri.y} {ri.width} {ri.height}";
                case SerializedPropertyType.Rect:
                    var r = property.rectValue;
                    return $"{Format(r.x)} {Format(r.y)} {Format(r.width)} {Format(r.height)}";
                case SerializedPropertyType.Color:
                    var c = property.colorValue;
                    return $"{Format(c.r)} {Format(c.g)} {Format(c.b)} {Format(c.a)}";
                case SerializedPropertyType.ObjectReference:
                    return DescribeObject(property.objectReferenceValue);
                case SerializedPropertyType.ManagedReference:
                    return DescribeReference(property);
                default:
                    return null;
            }
        }

        /// <summary>
        /// The tokens as the text <see cref="Describe"/> would give for that value, so the two can be
        /// compared. Returns null and sets <paramref name="error"/> if they don't fit the property's type.
        /// </summary>
        public static string Normalize(SerializedProperty property, string[] tokens, out string error) {
            error = null;
            switch (property.propertyType) {
                case SerializedPropertyType.Integer:
                    return Longs(tokens, 1, out error);
                case SerializedPropertyType.ArraySize:
                    var size = Longs(tokens, 1, out error);
                    if (size != null && size.StartsWith("-")) {
                        error = "an array size can't be negative.";
                        return null;
                    }
                    return size;
                case SerializedPropertyType.Boolean:
                    if (tokens.Length == 1 && (tokens[0].Equals("true", StringComparison.OrdinalIgnoreCase) || tokens[0].Equals("false", StringComparison.OrdinalIgnoreCase))) {
                        return tokens[0].ToLowerInvariant();
                    }
                    error = "expected true or false.";
                    return null;
                case SerializedPropertyType.Float:
                    return Floats(tokens, 1, out error);
                case SerializedPropertyType.String:
                    if (tokens.Length != 1) {
                        error = "expected one value. Put text with spaces in \"double quotes\".";
                        return null;
                    }
                    return tokens[0];
                case SerializedPropertyType.Enum:
                    if (tokens.Length == 1) {
                        foreach (var name in property.enumNames) {
                            if (name.Equals(tokens[0], StringComparison.OrdinalIgnoreCase)) {
                                return name;
                            }
                        }
                    }
                    error = $"expected one of: {string.Join(", ", property.enumNames)}.";
                    return null;
                case SerializedPropertyType.Vector2Int:
                    return Longs(tokens, 2, out error);
                case SerializedPropertyType.Vector3Int:
                    return Longs(tokens, 3, out error);
                case SerializedPropertyType.RectInt:
                    return Longs(tokens, 4, out error);
                case SerializedPropertyType.Vector2:
                    return Floats(tokens, 2, out error);
                case SerializedPropertyType.Vector3:
                    return Floats(tokens, 3, out error);
                case SerializedPropertyType.Rect:
                    return Floats(tokens, 4, out error);
                case SerializedPropertyType.Color:
                    // Alpha can be left out, for an opaque colour.
                    var color = Floats(tokens.Length == 3 ? new[] { tokens[0], tokens[1], tokens[2], "1" } : tokens, 4, out error);
                    if (color == null) {
                        error = "expected a colour as 3 or 4 numbers from 0 to 1: r g b, or r g b a.";
                    }
                    return color;
                case SerializedPropertyType.ObjectReference:
                    if (tokens.Length != 1) {
                        error = "expected an asset path or none. Put a path with spaces in \"double quotes\".";
                        return null;
                    }
                    if (tokens[0].Equals(None, StringComparison.OrdinalIgnoreCase)) {
                        return None;
                    }
                    var asset = FindAsset(property, tokens[0], out error);
                    return asset == null ? null : DescribeObject(asset);
                case SerializedPropertyType.ManagedReference:
                    var type = FindReferenceType(property, tokens, out error);
                    if (error != null) {
                        return null;
                    }
                    return type == null ? None : SerializeReferenceTypes.NameOf(type, SerializeReferenceTypes.Usable(SerializeReferenceTypes.FieldType(property)));
                default:
                    error = $"fields of type {property.propertyType} can't be edited from text.";
                    return null;
            }
        }

        /// <summary>
        /// Writes the tokens into the property without applying its SerializedObject. Returns an error,
        /// or null. Call <see cref="Normalize"/> first, so the tokens are known to fit.
        /// </summary>
        public static string Write(SerializedProperty property, string[] tokens) {
            var text = Normalize(property, tokens, out string error);
            if (text == null) {
                return error;
            }
            var parts = text.Split(' ');
            switch (property.propertyType) {
                case SerializedPropertyType.Integer:
                    property.longValue = long.Parse(text, invariant);
                    break;
                case SerializedPropertyType.ArraySize:
                    int oldSize = property.intValue;
                    property.intValue = int.Parse(text, invariant);
                    UnshareNewElements(property, oldSize);
                    break;
                case SerializedPropertyType.Boolean:
                    property.boolValue = text == "true";
                    break;
                case SerializedPropertyType.Float:
                    property.floatValue = float.Parse(text, invariant);
                    break;
                case SerializedPropertyType.String:
                    property.stringValue = text;
                    break;
                case SerializedPropertyType.Enum:
                    property.enumValueIndex = Array.IndexOf(property.enumNames, text);
                    break;
                case SerializedPropertyType.Vector2Int:
                    property.vector2IntValue = new Vector2Int(Int(parts[0]), Int(parts[1]));
                    break;
                case SerializedPropertyType.Vector3Int:
                    property.vector3IntValue = new Vector3Int(Int(parts[0]), Int(parts[1]), Int(parts[2]));
                    break;
                case SerializedPropertyType.RectInt:
                    property.rectIntValue = new RectInt(Int(parts[0]), Int(parts[1]), Int(parts[2]), Int(parts[3]));
                    break;
                case SerializedPropertyType.Vector2:
                    property.vector2Value = new Vector2(Float(parts[0]), Float(parts[1]));
                    break;
                case SerializedPropertyType.Vector3:
                    property.vector3Value = new Vector3(Float(parts[0]), Float(parts[1]), Float(parts[2]));
                    break;
                case SerializedPropertyType.Rect:
                    property.rectValue = new Rect(Float(parts[0]), Float(parts[1]), Float(parts[2]), Float(parts[3]));
                    break;
                case SerializedPropertyType.Color:
                    property.colorValue = new Color(Float(parts[0]), Float(parts[1]), Float(parts[2]), Float(parts[3]));
                    break;
                case SerializedPropertyType.ObjectReference:
                    var asset = text == None ? null : FindAsset(property, tokens[0], out _);
                    property.objectReferenceValue = asset;
                    // Unity silently refuses an asset of the wrong type.
                    if (property.objectReferenceValue != asset) {
                        return $"'{text}' isn't a type this field can hold.";
                    }
                    break;
                case SerializedPropertyType.ManagedReference:
                    // A new instance with the class's defaults. Nothing carries over from the old one.
                    var type = FindReferenceType(property, tokens, out error);
                    property.managedReferenceValue = type == null ? null : Activator.CreateInstance(type);
                    break;
            }
            return null;
        }

        /// <summary>
        /// The type an object reference field holds, such as "Sprite", or null if Unity doesn't say.
        /// </summary>
        public static string ReferenceTypeName(SerializedProperty property) {
            var match = referenceType.Match(property.type);
            return match.Success ? match.Groups[1].Value : null;
        }

        /// <summary>
        /// Whether an object of <paramref name="type"/> fits a field holding <paramref name="typeName"/>,
        /// matching the class or any base class by name. A null name fits anything.
        /// </summary>
        public static bool Fits(Type type, string typeName) {
            if (typeName == null) {
                return true;
            }
            for (var t = type; t != null; t = t.BaseType) {
                if (t.Name == typeName) {
                    return true;
                }
            }
            return false;
        }

        // A main asset by its path, and a sub-asset, such as one sprite of a sheet, as path#Name.
        static string DescribeObject(UnityEngine.Object value) {
            if (value == null) {
                return None;
            }
            var path = AssetDatabase.GetAssetPath(value);
            if (string.IsNullOrEmpty(path)) {
                return $"scene object '{value.name}'";
            }
            return AssetDatabase.IsMainAsset(value) ? path : $"{path}#{value.name}";
        }

        // 'path' is the main asset, or the only object at the path that fits the field, such as the
        // sprite of a texture imported as one sprite. 'path#Name' is the object called Name that fits.
        static UnityEngine.Object FindAsset(SerializedProperty property, string text, out string error) {
            error = null;
            text = text.Replace('\\', '/');
            int hash = text.LastIndexOf('#');
            var path = hash >= 0 ? text.Substring(0, hash) : text;
            var name = hash >= 0 ? text.Substring(hash + 1) : null;
            var main = AssetDatabase.LoadMainAssetAtPath(path);
            if (main == null) {
                error = $"there's no asset at '{path}'.";
                return null;
            }
            var typeName = ReferenceTypeName(property);
            if (name == null && Fits(main.GetType(), typeName)) {
                return main;
            }

            var fitting = new List<UnityEngine.Object>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path)) {
                if (asset != null && Fits(asset.GetType(), typeName) && (name == null || asset.name == name)) {
                    fitting.Add(asset);
                }
            }
            if (fitting.Count == 1) {
                return fitting[0];
            }
            var holds = typeName ?? "object";
            if (name != null) {
                error = fitting.Count == 0
                    ? $"'{path}' has no {holds} called '{name}'."
                    : $"'{path}' has {fitting.Count} objects of type {holds} called '{name}'.";
            }
            else {
                error = fitting.Count == 0
                    ? $"'{path}' is a {main.GetType().Name}, and this field holds a {holds}."
                    : $"'{path}' has {fitting.Count} objects of type {holds}. Name one with '{path}#Name'.";
            }
            return null;
        }

        // A new list element starts as a copy of the last one, but a [SerializeReference] field inside
        // it, such as a talk variant's condition, still points at the last element's instance, so
        // editing one would change both. Gives each such field in the new elements its own copy.
        static void UnshareNewElements(SerializedProperty sizeProperty, int oldSize) {
            var serialized = sizeProperty.serializedObject;
            var arrayPath = sizeProperty.propertyPath.Substring(0, sizeProperty.propertyPath.Length - ".Array.size".Length);
            int newSize = sizeProperty.intValue;
            for (int i = oldSize; i < newSize; i++) {
                var element = serialized.FindProperty($"{arrayPath}.Array.data[{i}]");
                // Only the outermost references: copying one copies everything nested inside it.
                var paths = new List<string>();
                var end = element.GetEndProperty();
                var iterator = element.Copy();
                bool enterChildren = true;
                while (iterator.Next(enterChildren) && !SerializedProperty.EqualContents(iterator, end)) {
                    bool isReference = iterator.propertyType == SerializedPropertyType.ManagedReference;
                    if (isReference && iterator.managedReferenceValue != null) {
                        paths.Add(iterator.propertyPath);
                    }
                    enterChildren = !isReference;
                }
                foreach (var path in paths) {
                    var reference = serialized.FindProperty(path);
                    var value = reference.managedReferenceValue;
                    reference.managedReferenceValue = JsonUtility.FromJson(JsonUtility.ToJson(value), value.GetType());
                }
            }
        }

        // The class's name, or none. A class the field couldn't hold, such as one renamed since, has no
        // usable name, so it's described as Unity stores it and can only be replaced.
        static string DescribeReference(SerializedProperty property) {
            var fieldType = SerializeReferenceTypes.FieldType(property);
            var current = SerializeReferenceTypes.CurrentType(property);
            if (current == null) {
                var stored = property.managedReferenceFullTypename;
                return string.IsNullOrEmpty(stored) ? None : $"missing class '{stored}'";
            }
            return fieldType == null ? current.FullName : SerializeReferenceTypes.NameOf(current, SerializeReferenceTypes.Usable(fieldType));
        }

        // The named class, or null for none. Sets error if the tokens don't name a class the field can hold.
        static Type FindReferenceType(SerializedProperty property, string[] tokens, out string error) {
            error = null;
            if (tokens.Length != 1) {
                error = "expected one class name, or none.";
                return null;
            }
            if (tokens[0].Equals(None, StringComparison.OrdinalIgnoreCase)) {
                return null;
            }
            var fieldType = SerializeReferenceTypes.FieldType(property);
            if (fieldType == null) {
                error = $"can't find the field's type, '{property.managedReferenceFieldTypename}'.";
                return null;
            }
            return SerializeReferenceTypes.Find(tokens[0], fieldType, out error);
        }

        static string Longs(string[] tokens, int count, out string error) {
            error = null;
            if (tokens.Length != count) {
                error = count == 1 ? "expected one whole number." : $"expected {count} whole numbers.";
                return null;
            }
            var texts = new string[count];
            for (int i = 0; i < count; i++) {
                if (!int.TryParse(tokens[i], NumberStyles.Integer, invariant, out int value)) {
                    error = $"'{tokens[i]}' isn't a whole number.";
                    return null;
                }
                texts[i] = value.ToString(invariant);
            }
            return string.Join(" ", texts);
        }

        static string Floats(string[] tokens, int count, out string error) {
            error = null;
            if (tokens.Length != count) {
                error = count == 1 ? "expected one number." : $"expected {count} numbers.";
                return null;
            }
            var texts = new string[count];
            for (int i = 0; i < count; i++) {
                if (!float.TryParse(tokens[i], NumberStyles.Float, invariant, out float value)) {
                    error = $"'{tokens[i]}' isn't a number.";
                    return null;
                }
                texts[i] = Format(value);
            }
            return string.Join(" ", texts);
        }

        static string Format(float value) {
            return value.ToString("R", invariant);
        }

        static int Int(string text) {
            return int.Parse(text, invariant);
        }

        static float Float(string text) {
            return float.Parse(text, invariant);
        }
    }
}
