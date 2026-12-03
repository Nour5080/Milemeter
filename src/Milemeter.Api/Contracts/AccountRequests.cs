using System.ComponentModel.DataAnnotations;

namespace Milemeter.Api.Contracts;

public sealed record DeleteAccountRequest([Required] string Password);
