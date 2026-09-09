namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Outbox.Models;

public enum OutboxStatus : short
{
    Pending = 1,
    Publishing = 2,
    Published = 3,
    PublishFailed = 4
}
