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
        public static up02_2Entities Context = new up02_2Entities();
        public static User CurrentUser;
    }
}
