using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using SecureFlight.Api.Models;
using SecureFlight.Api.Utils;
using SecureFlight.Core.Entities;
using SecureFlight.Core.Interfaces;

namespace SecureFlight.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class FlightsController(IService<Flight> flightService, IService<PassengerFlight> passengerFlightService, IService<Passenger> passengerService, IMapper mapper)
    : SecureFlightBaseController(mapper)
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<FlightDataTransferObject>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ErrorResponseActionResult))]
    public async Task<IActionResult> Get()
    {
        var flights = await flightService.GetAllAsync();
        return MapResultToDataTransferObject<IReadOnlyList<Flight>, IReadOnlyList<FlightDataTransferObject>>(flights);
    }

    [HttpPatch]
    [ProducesResponseType(typeof(IEnumerable<FlightDataTransferObject>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ErrorResponseActionResult))]
    public async Task<IActionResult> Patch(long flightId, string personId)
    {
        try
        {
            // Create a new PassengerFlight entity
            var passengerFlight = new PassengerFlight
            {
                PassengerId = personId,
                FlightId = flightId
            };

            // Add the PassengerFlight to the database
            var result = await passengerFlightService.AddAsync(passengerFlight);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ErrorResponseActionResult))]
    public async Task<IActionResult> Delete(long flightId, string passengerId)
    {
        try
        {
            // Find the existing PassengerFlight entity
            var existingPassengerFlights = await passengerFlightService.FilterAsync(pf => 
                pf.FlightId == flightId && pf.PassengerId == passengerId);

            if (!existingPassengerFlights.Succeeded || !existingPassengerFlights.Result.Any())
            {
                return NotFound("Passenger is not assigned to this flight");
            }

            // Remove the PassengerFlight from the database
            var passengerFlightToDelete = existingPassengerFlights.Result.First();
            var result = await passengerFlightService.DeleteAsync(passengerFlightToDelete);

            var passengerFlights = await passengerFlightService.FilterAsync(pf => pf.PassengerId == passengerId);
            if (!passengerFlights.Result.Any())
            {
                var passengerResult = await passengerService.FilterAsync(pf => pf.Id == passengerId);
                if (passengerResult.Succeeded && passengerResult.Result.Any())
                {
                    var passengerToDelete = passengerResult.Result.First();
                    await passengerService.DeleteAsync(passengerToDelete);
                }
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
//vinicius.barbosa@beon.tech