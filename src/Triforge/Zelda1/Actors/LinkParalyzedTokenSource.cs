using System;
using System.Collections.Generic;

namespace Triforge.Zelda1.Actors;

internal sealed class LinkParalyzedTokenSource
{
	public sealed class Token : IDisposable
	{
		private readonly long _id;

		private readonly LinkParalyzedTokenSource _source;

		private bool _isDisposed;

		public Token(long id, LinkParalyzedTokenSource source)
		{
			_id = id;
			_source = source;
			_source._activeIds.Add(_id);
		}

		public void Dispose()
		{
			if (!_isDisposed)
			{
				_source._activeIds.Remove(_id);
				_isDisposed = true;
			}
		}
	}

	private long _idCounter;

	private readonly HashSet<long> _activeIds = new HashSet<long>();

	public bool IsParalyzed => _activeIds.Count > 0;

	public Token Create()
	{
		return new Token(_idCounter++, this);
	}

	public void Clear()
	{
		_activeIds.Clear();
		_idCounter = 0L;
	}
}
