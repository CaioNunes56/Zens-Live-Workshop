using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// The generated ModProjectile's per-projectile state: one private instance field per (owner, slot), named
    /// <c>{base}{index}{Key}</c> (e.g. delay0FireTick, tileImpactLink0Triggers) and declared once, in allocation order.
    /// The same order is the multiplayer order: SendExtraAI writes the <see cref="StateSync.Synced"/> fields in it and
    /// ReceiveExtraAI reads them in it, so writer and reader always match. Instance fields are per projectile:
    /// tModLoader creates a new ModProjectile for every projectile (ModType.NewInstance: Activator.CreateInstance),
    /// so field initializers give every projectile the slots' initial values.
    /// </summary>
    internal sealed class GeneratedStateFields
    {
        private const string FieldIndent = "\t\t";
        private const string StatementIndent = "\t\t\t";
        private const string WriterParameter = "writer";
        private const string ReaderParameter = "reader";

        private sealed class Field
        {
            public IStateOwner Owner;
            public StateSlot Slot;
            public string Name;
        }

        private readonly List<Field> _fields = new();
        private readonly Dictionary<(IStateOwner, StateSlot), Field> _byKey = new();
        private readonly HashSet<IStateOwner> _allocatedOwners = new();
        private readonly Dictionary<string, int> _nextIndexByBase = new(StringComparer.Ordinal);
        private readonly HashSet<string> _usedNames;

        /// <param name="reservedNames">Other members of the generated class, so a state field can never take their name.</param>
        public GeneratedStateFields(IEnumerable<string> reservedNames)
        {
            _usedNames = new HashSet<string>(reservedNames ?? Array.Empty<string>(), StringComparer.Ordinal);
        }

        public bool HasSyncedFields => _fields.Any(stateField => stateField.Slot.IsSynced);

        /// <summary>The namespaces the fields need beyond the generated file's fixed usings (BinaryWriter/BinaryReader for sync).</summary>
        public IEnumerable<string> RequiredUsings => HasSyncedFields ? new[] { "System.IO" } : Array.Empty<string>();

        /// <summary>
        /// Gives every slot <paramref name="owner"/> currently declares a field. Owners with slots are numbered per
        /// <paramref name="baseName"/> in allocation order (delay0, delay1...). An owner is allocated once; owners
        /// without slots get no number.
        /// </summary>
        public void Allocate(IStateOwner owner, string baseName)
        {
            if (owner == null || !_allocatedOwners.Add(owner))
                return;

            IReadOnlyList<StateSlot> slots = owner.StateSlots;
            if (slots.Count == 0)
                return;

            string identifierBase = ToIdentifier(baseName);
            _nextIndexByBase.TryGetValue(identifierBase, out int index);
            _nextIndexByBase[identifierBase] = index + 1;

            foreach (StateSlot slot in slots)
            {
                if (_byKey.ContainsKey((owner, slot)))
                    throw new InvalidOperationException($"{identifierBase}: the state slot \"{slot.Key}\" is declared twice.");

                Field field = new Field
                {
                    Owner = owner,
                    Slot = slot,
                    Name = UniqueName(identifierBase + index.ToString(CultureInfo.InvariantCulture) + slot.Key),
                };
                _fields.Add(field);
                _byKey[(owner, slot)] = field;
            }
        }

        public bool TryGetName(IStateOwner owner, StateSlot slot, out string name)
        {
            bool found = _byKey.TryGetValue((owner, slot), out Field field);
            name = found ? field.Name : null;
            return found;
        }

        /// <summary>The field of (<paramref name="owner"/>, <paramref name="slot"/>); throws when it wasn't allocated (a generator bug).</summary>
        public string Name(IStateOwner owner, StateSlot slot) =>
            TryGetName(owner, slot, out string name)
                ? name
                : throw new InvalidOperationException($"No generated field for the state slot \"{slot?.Key}\": its owner wasn't allocated, or doesn't declare it.");

        /// <summary><c>field = value;</c> (3-tab indent), then <c>Projectile.netUpdate = true;</c> for a synced slot, so the owner sends it.</summary>
        public string Assignment(IStateOwner owner, StateSlot slot, string valueExpression)
        {
            string code = $"{StatementIndent}{Name(owner, slot)} = {valueExpression};\n";
            if (slot.IsSynced)
                code += $"{StatementIndent}{GeneratedCodeConstants.ProjectileNetUpdate} = true;\n";
            return code;
        }

        /// <summary>The slot back to its initial value (<see cref="Assignment"/> of its literal): a repeating block's new cycle.</summary>
        public string ResetAssignment(IStateOwner owner, StateSlot slot) => Assignment(owner, slot, Literal(slot.ValueType, slot.InitialValue));

        /// <summary>One <c>private T name;</c> line per field (with <c>= initial</c> when it isn't the type's default).</summary>
        public void AppendDeclarations(StringBuilder builder)
        {
            foreach (Field field in _fields)
            {
                string initializer = IsDefault(field.Slot) ? string.Empty : " = " + Literal(field.Slot.ValueType, field.Slot.InitialValue);
                builder.AppendLine($"{FieldIndent}private {TypeName(field.Slot.ValueType)} {field.Name}{initializer};");
            }
        }

        /// <summary>
        /// SendExtraAI and ReceiveExtraAI for the synced fields, in declaration order, or an empty string when none is
        /// synced (local-only state needs no packet data). tModLoader calls them for every SyncProjectile message: on
        /// the projectile's creation and whenever its owner set Projectile.netUpdate (ModProjectile.cs docs).
        /// </summary>
        public string GenerateNetSyncMethods()
        {
            List<Field> synced = _fields.Where(stateField => stateField.Slot.IsSynced).ToList();
            if (synced.Count == 0)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine();
            builder.AppendLine($"{FieldIndent}// Multiplayer: the owner's synced state, in this order on both sides.");
            builder.AppendLine($"{FieldIndent}{GeneratedCodeConstants.ModProjectileSendExtraAISignature}");
            builder.AppendLine($"{FieldIndent}{{");
            foreach (Field field in synced)
            {
                foreach (string line in WriteStatements(field))
                    builder.AppendLine(StatementIndent + line);
            }
            builder.AppendLine($"{FieldIndent}}}");
            builder.AppendLine();
            builder.AppendLine($"{FieldIndent}{GeneratedCodeConstants.ModProjectileReceiveExtraAISignature}");
            builder.AppendLine($"{FieldIndent}{{");
            foreach (Field field in synced)
            {
                builder.AppendLine($"{StatementIndent}{field.Name} = {ReadExpression(field.Slot.ValueType)};");
            }
            builder.AppendLine($"{FieldIndent}}}");
            return builder.ToString();
        }

        // --- per-type code: keep in step with StateSlot.IsSupportedType ---

        private static string TypeName(Type type) =>
            type == typeof(int) ? "int"
            : type == typeof(float) ? "float"
            : type == typeof(bool) ? "bool"
            : type == typeof(Vector2) ? "Vector2"
            : throw Unsupported(type);

        private static bool IsDefault(StateSlot slot) => Equals(slot.InitialValue, Activator.CreateInstance(slot.ValueType));

        private static string Literal(Type type, object value) =>
            type == typeof(int) ? ((int)value).ToString(CultureInfo.InvariantCulture)
            : type == typeof(float) ? GeneratedCodeFormat.Float((float)value)
            : type == typeof(bool) ? ((bool)value ? "true" : "false")
            : type == typeof(Vector2) ? $"new Vector2({GeneratedCodeFormat.Float(((Vector2)value).X)}, {GeneratedCodeFormat.Float(((Vector2)value).Y)})"
            : throw Unsupported(type);

        /// <summary>BinaryWriter.Write overloads (int, float, bool; a Vector2 as X then Y), as ExampleMod's ExampleLastPrismBeam writes a float.</summary>
        private static IEnumerable<string> WriteStatements(Field field)
        {
            Type type = field.Slot.ValueType;
            if (type == typeof(Vector2))
                return new[] { $"{WriterParameter}.Write({field.Name}.X);", $"{WriterParameter}.Write({field.Name}.Y);" };
            if (type == typeof(int) || type == typeof(float) || type == typeof(bool))
                return new[] { $"{WriterParameter}.Write({field.Name});" };
            throw Unsupported(type);
        }

        /// <summary>The BinaryReader call matching <see cref="WriteStatements"/> (C# evaluates the Vector2 arguments left to right: X, then Y).</summary>
        private static string ReadExpression(Type type) =>
            type == typeof(int) ? $"{ReaderParameter}.ReadInt32()"
            : type == typeof(float) ? $"{ReaderParameter}.ReadSingle()"
            : type == typeof(bool) ? $"{ReaderParameter}.ReadBoolean()"
            : type == typeof(Vector2) ? $"new Vector2({ReaderParameter}.ReadSingle(), {ReaderParameter}.ReadSingle())"
            : throw Unsupported(type);

        private static Exception Unsupported(Type type) => new NotSupportedException($"No generated code for state of type {type.Name}.");

        private string UniqueName(string candidate)
        {
            string name = candidate;
            for (int suffix = 2; !_usedNames.Add(name); suffix++)
            {
                name = candidate + "_" + suffix.ToString(CultureInfo.InvariantCulture);
            }
            return name;
        }

        /// <summary>"Bounce Block" -> "bounceBlock": letters and digits only, lower-case first letter, never empty or starting with a digit.</summary>
        private static string ToIdentifier(string baseName)
        {
            StringBuilder builder = new StringBuilder();
            bool upperNext = false;
            foreach (char c in baseName ?? string.Empty)
            {
                if (!char.IsLetterOrDigit(c))
                {
                    upperNext = builder.Length > 0;
                    continue;
                }
                builder.Append(builder.Length == 0 ? char.ToLowerInvariant(c) : upperNext ? char.ToUpperInvariant(c) : c);
                upperNext = false;
            }
            if (builder.Length == 0 || char.IsDigit(builder[0]))
                builder.Insert(0, "state");
            return builder.ToString();
        }
    }
}
