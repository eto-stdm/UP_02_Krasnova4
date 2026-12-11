using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UP_02_Krasnova4.Models;

namespace UP_02_Krasnova4
{
    internal class Core
    {
        public static up02_1Entities Context = new up02_1Entities();
        public static User CurrentUser;
    }
}
