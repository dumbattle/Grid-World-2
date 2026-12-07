using System;
using System.Collections.Generic;
using UnityEditor;

namespace GridWorld {
    /// <summary>
    /// The classes a <c>[SerializeReference]</c> field can hold, and their names in edit files: the
    /// short class name, or <c>Namespace.Class</c> when another usable class shares the short name.
    /// The cutscene picker and feature edits share it, so both offer the same classes.
    /// </summary>
    public static class SerializeReferenceTypes {
        static readonly Dictionary<Type, List<Type>> baseType2usable = new Dictionary<Type, List<Type>>();

        /// <summary>
        /// Serializable, non-abstract classes with a parameterless constructor that derive from or are
        /// <paramref name="baseType"/>, sorted by name. Cached until scripts reload.
        /// </summary>
        public static IReadOnlyList<Type> Usable(Type baseType) {
            if (baseType2usable.TryGetValue(baseType, out var usable)) {
                return usable;
            }
            usable = new List<Type>();
            if (IsUsable(baseType)) {
                usable.Add(baseType);
            }
            foreach (var type in TypeCache.GetTypesDerivedFrom(baseType)) {
                if (IsUsable(type)) {
                    usable.Add(type);
                }
            }
            usable.Sort(CompareNames);
            baseType2usable.Add(baseType, usable);
            return usable;
        }

        public static bool IsUsable(Type type) {
            return type.IsClass
                && !type.IsAbstract
                && !type.ContainsGenericParameters
                && type.IsSerializable
                && !typeof(UnityEngine.Object).IsAssignableFrom(type)
                && type.GetConstructor(Type.EmptyTypes) != null;
        }

        /// <summary>The field's declared type, or null if it can't be found.</summary>
        public static Type FieldType(SerializedProperty property) {
            return Resolve(property.managedReferenceFieldTypename);
        }

        /// <summary>The class the field holds now, or null when it's empty.</summary>
        public static Type CurrentType(SerializedProperty property) {
            return Resolve(property.managedReferenceFullTypename);
        }

        /// <summary>The name edit files use for the class, among the classes the field can hold.</summary>
        public static string NameOf(Type type, IReadOnlyList<Type> usable) {
            foreach (var other in usable) {
                if (other != type && other.Name == type.Name) {
                    return type.FullName;
                }
            }
            return type.Name;
        }

        /// <summary>
        /// The usable class with this short or full name. Returns null and sets
        /// <paramref name="error"/> if there's none, if the short name is ambiguous, or if the class
        /// exists but the field can't hold it.
        /// </summary>
        public static Type Find(string name, Type baseType, out string error) {
            error = null;
            var usable = Usable(baseType);
            var matches = new List<Type>();
            foreach (var type in usable) {
                if (type.FullName == name || type.Name == name) {
                    matches.Add(type);
                }
            }
            if (matches.Count == 1) {
                return matches[0];
            }
            if (matches.Count > 1) {
                var names = new List<string>();
                foreach (var type in matches) {
                    names.Add(type.FullName);
                }
                error = $"more than one class is called '{name}'. Use one of: {string.Join(", ", names)}.";
                return null;
            }

            // Only to explain the error: a class by that name that the field can't hold.
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                Type[] types;
                try {
                    types = assembly.GetTypes();
                }
                catch (System.Reflection.ReflectionTypeLoadException e) {
                    types = e.Types;
                }
                foreach (var type in types) {
                    if (type != null && (type.FullName == name || type.Name == name)) {
                        error = baseType.IsAssignableFrom(type)
                            ? $"'{name}' can't be stored here. It needs [Serializable], a parameterless constructor, and not to be abstract."
                            : $"'{name}' isn't a {baseType.Name}, so this field can't hold it.";
                        return null;
                    }
                }
            }
            error = $"there's no class called '{name}'.";
            return null;
        }

        // By short name, as the picker shows them, then by namespace.
        static int CompareNames(Type a, Type b) {
            int byName = string.CompareOrdinal(a.Name, b.Name);
            return byName != 0 ? byName : string.CompareOrdinal(a.FullName, b.FullName);
        }

        // Unity writes these as "Assembly Namespace.Class", with '/' before a nested class.
        static Type Resolve(string typename) {
            if (string.IsNullOrEmpty(typename)) {
                return null;
            }
            int space = typename.IndexOf(' ');
            if (space < 0) {
                return null;
            }
            var assembly = typename.Substring(0, space);
            var className = typename.Substring(space + 1).Replace('/', '+');
            return Type.GetType($"{className}, {assembly}");
        }
    }
}
