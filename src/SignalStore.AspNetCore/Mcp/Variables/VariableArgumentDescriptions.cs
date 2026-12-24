namespace SignalStore.AspNetCore.Mcp.Variables;

public static class VariableArgumentDescriptions
{
    public const string Namespaces =
        "Optional namespaces that each receive the same definition; the paths of the call are then relative to each of them (humidity becomes room1.humidity). "
        + "Ranges expand: floor{1..4}.room{1..5} means 20 namespaces, room{01..12} keeps the zeros. At most 5000 variables per call after the expansion.";

    public const string ValueShapes =
        "A value is plain JSON of the type of its variable: numbers, booleans and texts as they are; color as \"#RRGGBB\" or \"#RRGGBBAA\"; dateTime in ISO 8601 with offset; timeSpan as \"00:00:30\"; "
        + "vector3D {x,y,z}; quaternion {x,y,z,w}; matrix3 and matrix4 as the list of their cells row by row; array as a list; json as any JSON.";

    public const string ValueWrites =
        "Each write has a path and a value, optionally measuredAt (the instant of the measure, when it is not now) and createAs (a type, to create the variable when it is missing). "
        + "A measuredAt in the future or more than 10 seconds old counts as now; a recent one that is not newer than the last change of the variable is ignored. " + ValueShapes;
}
