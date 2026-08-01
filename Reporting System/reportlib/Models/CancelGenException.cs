using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ReportLib.reportlib.Models
{
	public class CancelGenException : Exception
    {
        public CancelGenException() : base("User requested cancel")
        {
            Console.WriteLine("User requested cancel");
        }

        public CancelGenException(string message) : base($"User requested cancel: {message}")
        {
            Console.WriteLine($"User requested cancel: {message}");
        }

    }
}
