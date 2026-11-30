using System;
using UnityEngine;

namespace Expecto.Utils
{
	[Serializable]
	public class InterfaceRef<TInterface, TObject>
		where TInterface : class
		where TObject : UnityEngine.Object
	{
		[SerializeField]
		protected TObject _target;

		[NonSerialized]
		private TInterface _value;

		public TInterface Value
		{
			get
			{
				if (_target == null)
				{
					_value = null;
					return null;
				}

				if (!ReferenceEquals(_value, _target))
				{
					_value = _target as TInterface;
				}

				return _value;
			}
		}

		public TObject Target => _target;

		public void SetTarget(TObject target)
		{
			_target = target;
			_value = target as TInterface;
		}

		public void SetValue(TInterface value)
		{
			SetTarget(value as TObject);
		}
	}

	[Serializable]
	public class InterfaceRef<T> : InterfaceRef<T, MonoBehaviour> where T : class
	{
	}
}
