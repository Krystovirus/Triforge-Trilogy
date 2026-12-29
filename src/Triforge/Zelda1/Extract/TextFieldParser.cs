using System;
using System.IO;
using System.Linq;

namespace Triforge.Zelda1.Extract;

internal sealed class TextFieldParser : IDisposable
{
	private readonly StreamReader _text;

	private string? _next;

	private bool _looked;

	public bool EndOfData
	{
		get
		{
			if (!_looked)
			{
				do
				{
					_next = _text.ReadLine();
				}
				while (_next != null && string.IsNullOrWhiteSpace(_next));
				_looked = true;
			}
			return _next == null;
		}
	}

	public TextFieldParser(Stream stream)
	{
		_text = new StreamReader(stream);
	}

	public void SetDelimiters(string comma)
	{
	}

	public string? ReadLine()
	{
		string? result = (EndOfData ? null : _next);
		_looked = false;
		return result;
	}

	public string[] ReadFields()
	{
		return (from v in ReadLine().Split(',')
			select v.Trim()).ToArray();
	}

	public void Dispose()
	{
		_text.Dispose();
	}
}
