using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UP_02_Krasnova4.Models
{
    public partial class PVZ
    {
        public string Address
        {
            get
            {
                return $"{index}, {City.city1}, {Street.street1}, д. {home}";
            }
        }
    }
}
