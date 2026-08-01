using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ReportLib
{
	public interface IRptContract
	{
		int Sum(int a, int b);
		object GetRptData(string spath);//get data by providing path. read from `${spath}/data.json`
		object GetRptDataEx(string jsonstr);//get data from provided json string
	}
}
