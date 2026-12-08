using System;

namespace GridWorld {
    public static class ProgressFunctions {
        /// <summary>The key's value, or 0 if it was never set.</summary>
        public static int GetProgress<T>(this T ctx, ProgressKeySO key)
                    where T : IWorldFunctionContext, IPerm_ReadProgress {
            return ctx.data.progress.id2value.TryGetValue(CheckKey(key), out int value) ? value : 0;
        }

        /// <summary>Adds <paramref name="amount"/> to the key's value. A negative amount is an error.</summary>
        public static void AdvanceProgress<T>(this T ctx, ProgressKeySO key, int amount)
                    where T : IWorldFunctionContext, IPerm_AdvanceProgress {
            string id = CheckKey(key);
            CheckNotNegative(key, amount, nameof(amount));
            var values = ctx.data.progress.id2value;
            values.TryGetValue(id, out int value);
            values[id] = checked(value + amount);
        }

        /// <summary>Raises the key's value to <paramref name="n"/>. A value already higher stays as it is.</summary>
        public static void RaiseProgress<T>(this T ctx, ProgressKeySO key, int n)
                    where T : IWorldFunctionContext, IPerm_AdvanceProgress {
            string id = CheckKey(key);
            CheckNotNegative(key, n, nameof(n));
            var values = ctx.data.progress.id2value;
            values.TryGetValue(id, out int value);
            values[id] = Math.Max(value, n);
        }

        /// <summary>Returns the key's ID, or throws if the key is missing or its ID is badly formed.</summary>
        internal static string CheckKey(ProgressKeySO key) {
            if (key == null) {
                throw new ArgumentNullException(nameof(key), "A progress key is missing.");
            }
            string error = FeatureIds.FindFormatError(key.keyId);
            if (error != null) {
                throw new ArgumentException($"Progress key '{key.name}' has a bad ID. {error}", nameof(key));
            }
            return key.keyId;
        }

        internal static void CheckNotNegative(ProgressKeySO key, int value, string paramName) {
            if (value < 0) {
                throw new ArgumentOutOfRangeException(paramName, $"Progress key '{key.name}' can't go down, so {value} isn't allowed.");
            }
        }
    }
}
