using System.ComponentModel;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Mcp.Ranges.Helpers;
using SignalStore.AspNetCore.Mcp.Variables.Dtos;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.AspNetCore.Mcp.Variables;

public sealed class DefineVariablesTools(VariablesDefinedByAnAgent definitions)
{
    const string PathDescription = "Path of the variable, such as room1.heater.isOn; relative when namespaces are given.";
    const string DescriptionDescription = "What the variable is for. When the variable exists and this is left out, it keeps its description.";
    const string TagsDescription = "At most 16 tags of at most 32 characters. When the variable exists and they are left out, it keeps its tags.";
    const string OnlyCheckDescription = "True checks and compiles everything and saves nothing.";

    const string ScriptAdvice =
        "Scripts are C#: call describe_script_language before writing the first one, and format them as in a C# source file, one statement per line. "
        + "To give the same script to many namespaces write it once as a function with set_function, then pass kind function and namespaces.";

    [McpServerTool(Name = "add_variables", Destructive = true)]
    [Description("Adds plain variables, the ones that hold a value written from outside, by effects or by actions. Type and semantics change only by replacing the variable: give numbers a unit now (list_units). Missing namespaces are created. "
        + "When namespaces run on their own grain, a rejection by one grain does not undo what the others added: read them back after an error.")]
    public Task<DefinedVariablesJson> AddVariables(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("Each variable has a path (ranges such as sensor{1..50} expand), a type and optionally startValue, semantics, description and tags. " + VariableArgumentDescriptions.ValueShapes)] IReadOnlyList<PlainVariableToAddJson> variables,
        CancellationToken cancellationToken,
        [Description("What to do with a variable that already exists: fail rejects the call, skip leaves it as it is, overwrite replaces it whole, with its kind, type, value, description and tags.")] VariableConflictPolicy onConflict = VariableConflictPolicy.Fail,
        [Description(VariableArgumentDescriptions.Namespaces)] IReadOnlyList<string>? namespaces = null,
        [Description(OnlyCheckDescription)] bool onlyCheck = false)
    {
        var expanded = variables.ExpandTheRangesOrReject(static variable => variable.Path, nameof(variables), namespaces);
        var request = new NewVariablesJson([.. expanded.Select(static variable => ToNewVariable(variable.Entry, variable.Path))], onConflict);
        return definitions.AddOrCheck(space, request, onlyCheck, cancellationToken);
    }

    [McpServerTool(Name = "set_computed_variable", Destructive = true)]
    [Description("Creates or replaces a computed variable: a script that returns a value from other variables and runs again when one of them changes. The answer holds the value just computed, or the error of the script. " + ScriptAdvice)]
    public Task<DefinedVariablesJson> SetComputedVariable(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description(PathDescription)] string path,
        [Description("kind inline: the type of the result and the source (an expression, or statements with return), which names the variables with their full paths: what it depends on is found in the script. "
            + "kind function: the name of a computedBody function and its arguments in order; it reads the variables of the namespace that contains this one.")] ComputedScriptJson script,
        CancellationToken cancellationToken,
        [Description("Meaning and unit of a numeric result; left out, it is unspecified.")] VariableSemantics? semantics = null,
        [Description(DescriptionDescription)] string? description = null,
        [Description(TagsDescription)] IReadOnlyList<string>? tags = null,
        [Description(VariableArgumentDescriptions.Namespaces)] IReadOnlyList<string>? namespaces = null,
        [Description(OnlyCheckDescription)] bool onlyCheck = false)
    {
        RejectAnInlineScriptForManyNamespaces(script is InlineComputedScriptJson, namespaces);
        return definitions.SetOrCheck(space, new VariablesToSet<ComputedDefinitionJson>(PathsOf(path, namespaces), new ComputedDefinitionJson(script, semantics), description, tags), onlyCheck, cancellationToken);
    }

    [McpServerTool(Name = "set_effect_variable", Destructive = true)]
    [Description("Creates or replaces an effect: a script that runs when one of its variables changes and writes other variables, all together at the end of the run. It can also create and remove variables, computed variables, effects and namespaces while it runs. "
        + "Its value tells the last run and the number of runs. An effect must do no harm when a run is repeated. " + ScriptAdvice)]
    public Task<DefinedVariablesJson> SetEffectVariable(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description(PathDescription)] string path,
        [Description("kind inline: the source, which names the variables with their full paths, and dependsOn, the full paths whose changes run it. What it reads and writes is found in the script: reading a variable does not make it run when that variable changes. "
            + "kind function: the name of an effectBody function and its arguments in order; it works on the variables of the namespace that contains this effect.")] EffectScriptJson script,
        CancellationToken cancellationToken,
        [Description("immediate runs it as soon as it is set, atTheFirstChange waits for a variable to change. Say it again when you replace an effect.")] EffectStartJson start = EffectStartJson.Immediate,
        [Description("Limits how often it runs. none: at every change. throttled: at most once per window, on its leading edge, trailing edge or both. debounced: once the changes stop for a window. Left out, there is no limit, also for an effect that had one.")] EffectPacingJson? pacing = null,
        [Description(DescriptionDescription)] string? description = null,
        [Description(TagsDescription)] IReadOnlyList<string>? tags = null,
        [Description(VariableArgumentDescriptions.Namespaces)] IReadOnlyList<string>? namespaces = null,
        [Description(OnlyCheckDescription)] bool onlyCheck = false)
    {
        RejectAnInlineScriptForManyNamespaces(script is InlineEffectScriptJson, namespaces);
        return definitions.SetOrCheck(space, new VariablesToSet<EffectDefinitionJson>(PathsOf(path, namespaces), new EffectDefinitionJson(script, start, pacing), description, tags), onlyCheck, cancellationToken);
    }

    [McpServerTool(Name = "set_cron_job_variable", Destructive = true)]
    [Description("Creates or replaces a schedule: a variable whose value tells the last firing. Computed variables and effects that depend on it run at each firing.")]
    public Task<DefinedVariablesJson> SetCronJobVariable(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description(PathDescription)] string path,
        [Description("Five cron fields (six with the seconds) in UTC, or an interval such as '@every 5s'.")] string expression,
        CancellationToken cancellationToken,
        [Description("What happens to the firings missed while the space was not running.")] CronRecovery recovery = CronRecovery.SkipMissed,
        [Description(DescriptionDescription)] string? description = null,
        [Description(TagsDescription)] IReadOnlyList<string>? tags = null,
        [Description(VariableArgumentDescriptions.Namespaces)] IReadOnlyList<string>? namespaces = null) =>
        definitions.SetOrCheck(space, new VariablesToSet<CronJobDefinitionJson>(PathsOf(path, namespaces), new CronJobDefinitionJson(expression, recovery), description, tags), onlyCheck: false, cancellationToken);

    static NewVariableJson ToNewVariable(PlainVariableToAddJson variable, VariablePath path) =>
        new(path, new PlainDefinitionJson(variable.Type, variable.Semantics) { StartValue = variable.StartValue }, variable.Description, variable.Tags);

    static IReadOnlyList<VariablePath> PathsOf(string path, IReadOnlyList<string>? namespaces)
    {
        IReadOnlyList<string> onlyPath = [path];
        return [.. onlyPath.ExpandTheRangesOrReject(static text => text, nameof(path), namespaces).Select(static expanded => expanded.Path)];
    }

    static void RejectAnInlineScriptForManyNamespaces(bool isInline, IReadOnlyList<string>? namespaces)
    {
        if (isInline && namespaces is not null)
        {
            throw new SignalStoreValidationException("An inline script names its variables with their full paths, so it cannot serve many namespaces: write it as a function with set_function, then set it here with kind function.");
        }
    }
}
