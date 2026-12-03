using System.ComponentModel.DataAnnotations;

namespace Milemeter.Api.Account;

public sealed record DeleteAccountRequest([Required] string Password);
