using SignalStore.HttpContracts.Streams.Dtos;

namespace SignalStore.Client.Streams;

public union LiveTreeNodesEvent(StreamedTreeNodeJson, MissingNamespaceJson);
