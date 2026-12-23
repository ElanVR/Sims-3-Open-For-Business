"""Extract actual modal-result commit and quote methods for controller tests."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def method(file,signature):
 text=(B/file).read_text();start=text.index(signature);end=text.index('{',start)+1;depth=1
 while depth:depth+=(text[end]=='{')-(text[end]=='}');end+=1
 return text[start:end]
def generate():
 source='using System;using System.Collections.Generic;namespace Elanvr.OpenForBusiness{public static partial class RestaurantMenuDialog{'+method('src/RestaurantMenuDialog.cs','private static bool ApplySelection(')+'}public static partial class RestaurantMenu{'+method('src/RestaurantMenu.cs','public static bool Quote(')+method('src/RestaurantMenu.cs','public static int Price(BusinessData')+method('src/RestaurantMenu.cs','public static int Price(RestaurantParty')+'}}'
 path=B/'build/RestaurantChoiceHost.cs';path.write_text(source);return path
