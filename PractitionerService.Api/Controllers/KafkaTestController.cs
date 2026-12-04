using Microsoft.AspNetCore.Mvc;
using PractitionerService.Application.DTOs;
using PractitionerService.Infrastructure.Messaging;

namespace PractitionerService.Api.Controllers;

[ApiController]
[Route("api/kafka")]
public class KafkaTestController(KafkaPractitionerProducer _producer) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> PublishImportEvent([FromBody] PractitionerImportEvent practitionerImportEvent, CancellationToken ct)
    {
        await _producer.PublishAsync(practitionerImportEvent, ct);
        return Accepted(new { status = "Published to Kafka", eventId = practitionerImportEvent.SourceEventId });
    }
}