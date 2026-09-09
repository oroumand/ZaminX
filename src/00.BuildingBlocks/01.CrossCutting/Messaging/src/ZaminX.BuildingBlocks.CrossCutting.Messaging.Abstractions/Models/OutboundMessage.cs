namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Models;

/// <summary>
/// A message ready to be handed to a broker: destination, serialized body and a stable id.
/// </summary>
public sealed record OutboundMessage(string Destination, string Body, Guid MessageId, bool Persistent = true);
