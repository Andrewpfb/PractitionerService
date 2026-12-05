using Microsoft.AspNetCore.Mvc;
using PractitionerService.Infrastructure.Messaging;
using PractitionerService.Application.Models.Dto;

namespace PractitionerService.Api.Controllers;

[ApiController]
[Route("api/kafka")]
public class KafkaTestController(KafkaPractitionerProducer _producer) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> PublishImportEvent([FromBody] PractitionerImportEventDto practitionerImportEvent, CancellationToken ct)
    {
        await _producer.PublishAsync(practitionerImportEvent, ct);
        return Accepted(new { status = "Published to Kafka", eventId = practitionerImportEvent.SourceEventId });
    }
}