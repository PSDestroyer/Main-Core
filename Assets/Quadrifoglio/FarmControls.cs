using System;
using System.Text.RegularExpressions;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Quadrifoglio
{
    internal enum FarmAction
    {
        Forward, Backward, Left, Right, Sprint, Jump, Interact, Journal, Cart, Sight,
        Ignition, Dismount, Refuel, Hand, Rake, Scythe, Brush, Harvest, LookBack,
        Confirm, AutoAdvance, MenuUp, MenuDown, MenuLeft, MenuRight
    }

    internal sealed class FarmControls
    {
        const int MouseLeft = -1, MouseRight = -2, MouseMiddle = -3, MouseBack = -4, MouseForward = -5;
        internal static readonly (FarmAction Action, string Label, int Default)[] Actions = {
            (FarmAction.Forward,"Move forward / drive",(int)Key.W),
            (FarmAction.Backward,"Move back / reverse",(int)Key.S),
            (FarmAction.Left,"Move left / steer",(int)Key.A),
            (FarmAction.Right,"Move right / steer",(int)Key.D),
            (FarmAction.Sprint,"Run / refuel petrol can",(int)Key.LeftShift),
            (FarmAction.Jump,"Jump / cut from cab / next line",(int)Key.Space),
            (FarmAction.Interact,"Interact / next journal tab",(int)Key.E),
            (FarmAction.Journal,"Open upgrades",(int)Key.Tab),
            (FarmAction.Cart,"Push or park cart / turn over",(int)Key.F),
            (FarmAction.Sight,"Raise or lower sight clover",(int)Key.V),
            (FarmAction.Ignition,"Ignition / previous journal tab",(int)Key.Q),
            (FarmAction.Dismount,"Step down from vehicle",(int)Key.G),
            (FarmAction.Refuel,"Refuel from petrol can",(int)Key.R),
            (FarmAction.Hand,"Select hand / first reply",(int)Key.Digit1),
            (FarmAction.Rake,"Select rake / second reply",(int)Key.Digit2),
            (FarmAction.Scythe,"Select scythe / leave dialogue",(int)Key.Digit3),
            (FarmAction.Brush,"Select brush cutter",(int)Key.Digit4),
            (FarmAction.Harvest,"Harvest / place clover in card",MouseLeft),
            (FarmAction.LookBack,"Look back from tractor",MouseRight),
            (FarmAction.Confirm,"Confirm / skip scene",(int)Key.Enter),
            (FarmAction.AutoAdvance,"Toggle automatic subtitles",(int)Key.T),
            (FarmAction.MenuUp,"Journal selection up",(int)Key.UpArrow),
            (FarmAction.MenuDown,"Journal selection down",(int)Key.DownArrow),
            (FarmAction.MenuLeft,"Journal selection left",(int)Key.LeftArrow),
            (FarmAction.MenuRight,"Journal selection right",(int)Key.RightArrow)
        };

        static readonly Regex Tokens = new(@"{([A-Za-z]+)}",RegexOptions.CultureInvariant);
        readonly int[] buttons = new int[Actions.Length];

        internal FarmControls(int[] saved)
        {
            Reset();
            if (saved==null) return;
            for (int i=0;i<Math.Min(saved.Length,buttons.Length);i++)
                {
                    // The old binding array included Spin Coin between Sight and Ignition.
                    int slot = saved.Length==Actions.Length+1 && i>=(int)FarmAction.Ignition ? i+1 : i;
                    if (Valid(saved[slot])) Swap(Actions[i].Action,saved[slot]);
                }
        }

        internal void Reset()
        {
            foreach (var (action,_,code) in Actions) buttons[(int)action]=code;
        }

        internal int[] Copy() => (int[])buttons.Clone();

        internal FarmAction? Swap(FarmAction action,int code)
        {
            if (!Valid(code)) return null;
            int index=(int)action;
            if (buttons[index]==code) return null;
            int other=Array.IndexOf(buttons,code);
            if (other>=0) buttons[other]=buttons[index];
            buttons[index]=code;
            return other>=0?(FarmAction)other:null;
        }

        static bool Valid(int code) => code is >=MouseForward and <=MouseLeft ||
            code>0 && code!=(int)Key.Escape && code!=(int)Key.None && Enum.IsDefined(typeof(Key),code);

        static ButtonControl MouseButton(int code) => Mouse.current is Mouse mouse ? code switch {
            MouseLeft=>mouse.leftButton, MouseRight=>mouse.rightButton, MouseMiddle=>mouse.middleButton,
            MouseBack=>mouse.backButton, MouseForward=>mouse.forwardButton, _=>null
        } : null;

        ButtonControl Button(FarmAction action)
        {
            int code=buttons[(int)action];
            return code<0?MouseButton(code):Keyboard.current?[(Key)code];
        }

        internal bool Pressed(FarmAction action,bool allowPrimaryClick=true)
        {
            if (!allowPrimaryClick && buttons[(int)action]==MouseLeft) return false;
            if (Button(action)?.wasPressedThisFrame==true) return true;
            return action==FarmAction.Confirm && buttons[(int)action]==(int)Key.Enter &&
                Array.IndexOf(buttons,(int)Key.NumpadEnter)<0 && Keyboard.current?.numpadEnterKey.wasPressedThisFrame==true;
        }

        internal bool Held(FarmAction action) => Button(action)?.isPressed==true;
        internal bool Uses(Key key) => Array.IndexOf(buttons,(int)key)>=0;

        internal static bool ReadNewBinding(out int code)
        {
            if (Keyboard.current is Keyboard keyboard)
                foreach (var key in keyboard.allKeys)
                    if (key.wasPressedThisFrame && Valid((int)key.keyCode))
                    {
                        code=(int)key.keyCode;
                        return true;
                    }
            for (int mouse=MouseLeft;mouse>=MouseForward;mouse--)
                if (MouseButton(mouse)?.wasPressedThisFrame==true)
                {
                    code=mouse;
                    return true;
                }
            code=0;
            return false;
        }

        internal string Label(FarmAction action)
        {
            int button=buttons[(int)action];
            return button switch {
                MouseLeft=>"LMB", MouseRight=>"RMB", MouseMiddle=>"MMB", MouseBack=>"Mouse 4", MouseForward=>"Mouse 5",
                (int)Key.LeftShift=>"L Shift", (int)Key.RightShift=>"R Shift",
                (int)Key.UpArrow=>"↑", (int)Key.DownArrow=>"↓", (int)Key.LeftArrow=>"←", (int)Key.RightArrow=>"→",
                >=(int)Key.Digit1 and <=(int)Key.Digit0=>((button-(int)Key.Digit1+1)%10).ToString(),
                _=>(Keyboard.current?[(Key)button]?.displayName ?? ((Key)button).ToString())
            };
        }

        internal string Expand(string text,bool russian) => text.IndexOf('{')<0?text:Tokens.Replace(text,match=>
        {
            if (!Enum.TryParse(match.Groups[1].Value,out FarmAction action)) return match.Value;
            string label=Label(action);
            return russian?FarmLocalization.Russian(label):label;
        });
    }
}
