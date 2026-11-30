using System;
using System.Collections.Generic;
using System.Text;

namespace AeroUrl.Core.Features.UrlShortening
{
    public interface IShortCodeEncoder
    {
        string Encode(long id);

        bool TryDecode(string code, out long id);
    }
}
