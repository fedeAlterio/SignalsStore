using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

[RegisterConverter, RegisterCopier]
public sealed class VariablePathConverter() : OneMemberContractConverter<VariablePath, string>(static path => path.Text, static text => new VariablePath(text));

[RegisterConverter, RegisterCopier]
public sealed class ActionNameConverter() : OneMemberContractConverter<ActionName, string>(static name => name.Text, static text => new ActionName(text));

[RegisterConverter, RegisterCopier]
public sealed class ActionParameterNameConverter() : OneMemberContractConverter<ActionParameterName, string>(static name => name.Text, static text => new ActionParameterName(text));

[RegisterConverter, RegisterCopier]
public sealed class FunctionNameConverter() : OneMemberContractConverter<FunctionName, string>(static name => name.Text, static text => new FunctionName(text));

[RegisterConverter, RegisterCopier]
public sealed class FunctionParameterNameConverter() : OneMemberContractConverter<FunctionParameterName, string>(static name => name.Text, static text => new FunctionParameterName(text));

[RegisterConverter, RegisterCopier]
public sealed class SpaceNameConverter() : OneMemberContractConverter<SpaceName, string>(static name => name.Text, static text => new SpaceName(text));
