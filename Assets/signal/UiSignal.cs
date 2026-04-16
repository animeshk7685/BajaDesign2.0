using System;
using System.Collections.Generic;
using strange.extensions.signal.impl;

using UnityEngine.EventSystems;


namespace app{
	[Serializable]
	public class UiSignal : Signal<string, string, Dictionary<string, object>>{}
}