using DCS.Domain.Roles;
using DCS.Domain.Workflows;
using DCS.Host.Features.Workflows.CreateWorkflowDefinition;
using DCS.Host.Features.Workflows.GetWorkflowDefinitionByCode;
using DCS.Infrastructure.Messaging;
using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DCS.Host.Seeding;

/// <summary>
/// Idempotently seeds the sample MSC data (from ddd/MSC/annexes/gates.yaml). Roles are created
/// directly (separate bounded context); the workflow is persisted THROUGH the CreateWorkflowDefinition
/// command so seeding exercises the full CQRS → domain → persistence path.
/// </summary>
internal sealed class MscSeeder(
    IMscDbContext dbContext,
    ISender sender,
    ILogger<MscSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken =
default)
    {
        if (await
dbContext.WorkflowDefinitions.AnyAsync(cancellationToken))
        {
            logger.LogInformation("MSC data already present; skipping seed.");
            return;
        }

        // 1. Roles — a separate bounded context, created directly.
        var roleResults = new[]
        {
              Role.Create("POW-4", "Power Authority Representative",
  "authority"),
              Role.Create("DCM", "Document Control Manager", "authority"),
              Role.Create("CTL", "Commissioning Test Lead", "engineering"),
          };

        foreach (var roleResult in roleResults)
        {
            if (roleResult.IsFailure)
                throw new InvalidOperationException($"Invalid seed role: {roleResult.Error.Message}");
            dbContext.Roles.Add(roleResult.Value);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var pow4Id = roleResults[0].Value.Id;
        var dcmId = roleResults[1].Value.Id;

        // 2. Workflow — persisted through the CQRS command.
        var command = new CreateWorkflowDefinitionCommand(
            "MSC",
            "Maintaining Snags Class A Guide List",
            1,
            true,
            [
                new CreateStageInput(1,
                      "Collecting and Reviewing New Class A Snags",
                      "Collect and review newly nominated Class A snags.",
                      [
                          new CreateGateInput("MSC-G02", "Sufficient Snag Threshold Gate",
                              GatePrimitive.Conditional, 1, pow4Id),
                      ]),
                  new CreateStageInput(2,
                      "Committee Meeting and Voting",
                      "Convene the committee, establish quorum, and vote on candidate snags.",
                      [
                          new CreateGateInput("MSC-G03", "Committee Quorum Gate",
                              GatePrimitive.NofN, 5, dcmId),
                          new CreateGateInput("MSC-G04", "Committee Vote Gate",
                              GatePrimitive.NofN, 3, dcmId),
                      ]),
                  new CreateStageInput(3,
                      "Guide List Revision and Release",
                      "Compile the revision package and release the new guide list version.",
                      [
                          new CreateGateInput("MSC-G06", "Release SLA Gate",
                              GatePrimitive.Sla, 1, pow4Id),
                      ]),
            ]);

        var createResult = await sender.Send(command, cancellationToken);
        if (createResult.IsFailure)
            throw new InvalidOperationException($"Failed to seed MSC workflow: {createResult.Error.Message}");

        // 3. Read back through the query to prove the round-trip.
        var readBack = await sender.Send(new
GetWorkflowDefinitionByCodeQuery("MSC"), cancellationToken);
        if (readBack.IsSuccess)
        {
            var definition = readBack.Value;
            var gateCount = definition.Stages.Sum(stage =>
stage.Gates.Count);
            logger.LogInformation(
                "Seeded and read back '{Code}' v{Version}: {StageCount} stages, {GateCount} gates.",
                definition.Code, definition.Version,
definition.Stages.Count, gateCount);
        }
    }
}