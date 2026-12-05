using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace BrawlArcano.Player {
    /// <summary>All gameplay commands are Unity Input System actions; no legacy Input polling.</summary>
    public sealed class ArcaneInput:IDisposable{
        readonly InputActionMap map=new InputActionMap("Arcane gameplay");
        readonly InputAction move,look,jump,dash,cast,ritual,release,cycle,next,prev,menu,score,inspect;
        readonly InputAction[] slots=new InputAction[8];
        public ArcaneInput(){
            move=map.AddAction("Move",InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            look=map.AddAction("Look",InputActionType.Value);look.AddBinding("<Mouse>/delta");
            jump=Bind("Jump","<Keyboard>/space","<Gamepad>/buttonSouth");
            dash=Bind("Dash","<Keyboard>/shift","<Gamepad>/leftShoulder");
            cast=Bind("Cast","<Mouse>/leftButton","<Gamepad>/rightTrigger");
            ritual=Bind("Ritual","<Keyboard>/r","<Gamepad>/buttonNorth");
            release=Bind("Release pointer","<Keyboard>/escape");
            next=Bind("Next spell","<Keyboard>/e");prev=Bind("Previous spell","<Keyboard>/q");
            cycle=map.AddAction("Wheel",InputActionType.Value);cycle.AddBinding("<Mouse>/scroll/y");
            inspect=Bind("Inspect artifact","<Keyboard>/i","<Gamepad>/dpad/up");
            menu=Bind("Grimoire","<Keyboard>/g");score=Bind("Score","<Keyboard>/tab");
            for(int i=0;i<8;i++)slots[i]=Bind("Slot "+(i+1),"<Keyboard>/"+(i+1));
            map.Enable();
        }
        InputAction Bind(string name,params string[] bindings){
            var a=map.AddAction(name,InputActionType.Button);foreach(var b in bindings)a.AddBinding(b);return a;
        }
        public Vector2 Move=>move.ReadValue<Vector2>(); public Vector2 Look=>look.ReadValue<Vector2>();
        public bool Jump=>jump.WasPressedThisFrame();public bool Dash=>dash.WasPressedThisFrame();
        public bool Cast=>cast.IsPressed();public bool CastPressed=>cast.WasPressedThisFrame();public bool Ritual=>ritual.WasPressedThisFrame();
        public bool Inspect=>inspect.WasPressedThisFrame();
        public bool Release=>release.WasPressedThisFrame();public bool Menu=>menu.WasPressedThisFrame();public bool Score=>score.IsPressed();
        public int Select(int current){
            for(int i=0;i<slots.Length;i++)if(slots[i].WasPressedThisFrame())return i;
            float w=cycle.ReadValue<float>();if(w<0||next.WasPressedThisFrame())return(current+1)%8;if(w>0||prev.WasPressedThisFrame())return(current+7)%8;return current;
        }
        public bool SelectChaos(bool blade){
            if(slots[0].WasPressedThisFrame())return false;
            if(slots[1].WasPressedThisFrame())return true;
            if(Mathf.Abs(cycle.ReadValue<float>())>.01f||next.WasPressedThisFrame()||prev.WasPressedThisFrame())return !blade;
            return blade;
        }
        public void Dispose(){map.Disable();map.Dispose();}
    }
}
