# Project C# style

The root `.editorconfig` shares this style with Rider/ReSharper for `Assets/Script`.
The analysis excluded `Mig29Script.cs` and the editor-only code in `IrSeeker.cs`;
the resulting rules apply to project scripts generally. Settings suggest naming
and syntax fixes and guide Reformat Code and code generation.

- Four spaces; block-scoped namespaces; braces on a new line.
- Explicit access modifiers and explicit variable types. Prefer target-typed `new`.
- PascalCase types, methods, properties, nonserialized public fields, and field
  constants; `I` prefix for interfaces. camelCase locals, parameters, and local
  constants. Private instance/runtime fields use `_camelCase`; static readonly
  fields use PascalCase, matching the existing lookup tables.
- Unity serialized fields use camelCase, including public fields Unity serializes.
  Renaming these fields requires Unity-aware refactoring to preserve prefab data.
- Use expression bodies for simple methods, properties, and accessors.
- Single-statement branches and loops omit braces and put the body on a new line.
- Keep field attributes on the declaration line and type attributes above the type.
- Keep `using` directives outside the namespace, with System directives first.
- Do not add a final newline to source files.

## Simulation units

Store simulation distances in metres, speed in metres/second, mass in kilograms,
time in seconds, frequency in hertz, power in watts and pressure in pascals.
Use base-unit values for constants, serialized settings and calculations;
convert only at instrument/display boundaries. Document angular units explicitly
because Unity rotation APIs use degrees while physics uses radians/second.
Keep dimensionless gains, Mach, g-loads and presentation scale factors explicit.
When changing a serialized unit or scale, migrate its asset values and prefab
overrides together; a field rename alone does not convert stored numbers.

## Member organization

Order each class or struct as follows:

1. Constants.
2. Static fields and properties.
3. Instance fields and properties.
4. Static methods.
5. Interface implementation members, including properties and methods.
6. Unity event methods, in lifecycle order.
7. Instance methods.

Group interface implementation members immediately after static methods.

Keep Unity events together: Reset/OnValidate, Awake, OnEnable, Start,
FixedUpdate, physics callbacks, Update, LateUpdate, rendering/editor callbacks,
application callbacks, OnDisable, OnDestroy. Helpers called by these events
belong below all Unity events. Put nested classes, structs, and enums in their
own source files instead.

Group instance fields and properties by purpose, mixing serialized settings,
runtime state, and accessors within each logical group. Within a group use
private, protected, internal, public order. Keep a property's explicit backing
field immediately before the property, even when that crosses the access order.
Logical grouping is a manual convention; EditorConfig cannot infer it.

Expose properties for data used across scripts. Use private setters when only
the declaring type writes the value. Keep shared setters where callers actually
write, such as flight-control inputs. Use private members for implementation
details, protected members for inheritance, and internal members for interaction
between project scripts. Preserve public UnityEvent handlers, interface members,
and overrides that require their existing accessibility. Keep serialized storage
names stable when introducing properties.

## Wrapping

Wrap calls and signatures with **three or more arguments/parameters**, one per
line. Keep the first component beside the opening parenthesis, align subsequent
components beneath it, and keep the closing parenthesis on the final line.
One or two components stay on one line even when long. A deliberately high
formatter margin prevents normal line length from introducing additional wraps.

```csharp
private void Initialize(float speed,
                        float altitude,
                        float throttle)
{
    SetData(speed,
            altitude,
            throttle);
}
```

Group related variables of the same type. With three or more declarations, break
after each comma and align the names. With one or two, keep the declaration on
one line. Rider exposes count thresholds for arguments and parameters but not
grouped C# declarations, so this last threshold remains a manual convention.
The formatter preserves and aligns those manual breaks.

```csharp
float speed = 200f, altitude = 1000f;
float pitch = 0f,
      yaw = 0f,
      roll = 0f;
```

Existing manual breaks are preserved globally so that reformatting does not
collapse grouped declarations. This also means an already multiline two-argument
call can retain its manual breaks; keep it on one line when writing/editing it.

## Rider

Enable **Editor | Inspection Settings | Read settings from editorconfig, project
settings and rule sets** for naming and inspection settings. Use **Reformat Code**
for layout; use the individual suggested fixes or a chosen cleanup profile for
syntax changes. These are editor suggestions, not compiler or CI errors.

References: [EditorConfig support](https://www.jetbrains.com/help/rider/Using_EditorConfig.html),
[naming rules](https://www.jetbrains.com/help/rider/Coding_Assistance__Naming_Style.html),
[line breaks](https://www.jetbrains.com/help/rider/EditorConfig_CSHARP_LineBreaksPageSchema.html).
