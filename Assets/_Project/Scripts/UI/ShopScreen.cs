using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The shop screen (0.1.29), for every shopkeeper: the co-op's Cashier Fern, Granny Edda and Dmitri. Opens when the local player
    /// talks to one, keeps the <see cref="ShopView"/> up to date and sends the basket to the host.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class ShopScreen : MonoBehaviour
    {
        const float k_RefreshSeconds = 0.2f;
        const float k_LeaveDistance = 7f;

        ShopView m_View;
        IShop m_Shop;
        InputAction m_CloseAction, m_PayAction;
        float m_NextRefresh;

        void OnEnable()
        {
            m_View = new ShopView(GetComponent<UIDocument>().rootVisualElement);
            m_View.PayClicked += OnPay;
            m_View.LeaveClicked += Close;
            Shops.OpenRequested += Open;

            m_CloseAction = new InputAction("CloseShop", InputActionType.Button, "<Keyboard>/escape");
            m_CloseAction.AddBinding("<Gamepad>/buttonEast");
            m_CloseAction.performed += OnClosePerformed;
            m_CloseAction.Enable();
            m_PayAction = new InputAction("PayShop", InputActionType.Button, "<Gamepad>/buttonNorth");
            m_PayAction.performed += OnPayPerformed;
            m_PayAction.Enable();
        }

        void OnDisable()
        {
            Close();
            Shops.OpenRequested -= Open;
            m_CloseAction.performed -= OnClosePerformed;
            m_CloseAction.Disable();
            m_CloseAction.Dispose();
            m_PayAction.performed -= OnPayPerformed;
            m_PayAction.Disable();
            m_PayAction.Dispose();
        }

        void OnClosePerformed(InputAction.CallbackContext context) => Close();

        void OnPayPerformed(InputAction.CallbackContext context)
        {
            if (m_Shop != null)
                m_View.Pay();
        }

        void Open(IShop shop)
        {
            if (shop == null || !shop.IsOpen || !TryPurse(shop, out var purse) || PanelState.IsOpen || !PanelState.TryOpen(this))
                return;
            m_Shop = shop;
            m_Shop.Answered += OnAnswered;
            m_Shop.OnOpened();
            m_View.ShowFocus(Gamepad.current != null);
            m_View.Show(shop, purse);
        }

        void Close()
        {
            if (m_Shop == null)
                return;
            m_Shop.Answered -= OnAnswered;
            m_Shop = null;
            m_View.Hide();
            PanelState.Close(this);
        }

        void Update()
        {
            if (m_Shop == null)
                return;
            // Dragged off, out of the game, or the shop is gone: put it away.
            var me = FirstPersonController.Local;
            if ((m_Shop is Object gone && gone == null) || !m_Shop.IsOpen || me == null || !TryPurse(m_Shop, out var purse)
                || Vector3.Distance(me.transform.position, m_Shop.Position) > k_LeaveDistance)
            {
                Close();
                return;
            }
            if (Time.unscaledTime < m_NextRefresh)
                return;
            m_NextRefresh = Time.unscaledTime + k_RefreshSeconds;
            m_View.Refresh(purse);
        }

        static bool TryPurse(IShop shop, out ShopPurse purse)
        {
            purse = default;
            var state = GameState.Instance;
            var backpack = InventoryContainer.LocalBackpack;
            if (state == null || !state.IsSpawned || backpack == null)
                return false;
            purse = new ShopPurse
            {
                Slots = backpack.Snapshot(),
                Legal = shop != null && shop.Theme == "coop", // the co-op is the one legal shop: NutriPay, or cash at the surcharge
                Clean = state.Clean,
                Dirty = state.Cash,
                Surcharge = state.CashSurcharge,
                CashRefused = !state.TakesCashFrom(Law.PlayerHeat.Local),
                Catalog = state.Catalog,
                Now = state.Now,
                SpoilRate = backpack.SpoilRate,
                Usable = backpack.UsableSlots,
            };
            purse.Cash = purse.Legal ? state.LegalPowerFor(Law.PlayerHeat.Local) : state.Cash;
            return true;
        }

        void OnPay(int[] basket) => m_Shop?.RequestCheckout(basket);

        void OnAnswered(PurchaseResult result, string line)
        {
            var bought = result == PurchaseResult.Ok;
            m_View.Resolved(bought, line);
            GameAudio.PlayLocal(bought ? SoundId.CashOut : SoundId.DealFailed);
            m_NextRefresh = 0f;
        }
    }
}
