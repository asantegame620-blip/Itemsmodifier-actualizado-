using System.Globalization;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using TerrariaApi.Server;
using TShockAPI;

namespace CustomItems;

[ApiVersion(2, 1)]
public class CustomItemsPlugin : TerrariaPlugin
{
    public override string Name => "CustomItems";
    public override string Author => "Custom";
    public override string Description => "Crea y entrega items modificados en español";
    public override Version Version => new(2, 1, 2);

    public CustomItemsPlugin(Main game) : base(game) { }

    public override void Initialize()
    {
        Commands.ChatCommands.Add(new Command("tshock.item.give", CustomItemCmd, "citem", "crearitem")
        {
            AllowServer = false,
            HelpText = "Uso: /citem <item> [daño <num>] [tamaño <num>] [velocidad <num>] [proyectil <id>] [empuje <num>] [color <hex>] [cantidad <num>]"
        });

        Commands.ChatCommands.Add(new Command("tshock.item.give", GiveCustomItemCmd, "gcitem", "daritem")
        {
            HelpText = "Uso: /gcitem <jugador> <item> [opciones...]"
        });
    }

    private void CustomItemCmd(CommandArgs args)
    {
        if (args.Parameters.Count < 1)
        {
            args.Player.SendErrorMessage("Uso: /citem <item> [daño <num>] [tamaño <num>] [velocidad <num>] [proyectil <id>] [color <hex>] [cantidad <num>]");
            return;
        }
        SpawnModifiedItem(args.Player, args.Player, args.Parameters, 0);
    }

    private void GiveCustomItemCmd(CommandArgs args)
    {
        if (args.Parameters.Count < 2)
        {
            args.Player.SendErrorMessage("Uso: /gcitem <jugador> <item> [opciones...]");
            return;
        }

        var players = TSPlayer.FindByNameOrID(args.Parameters.First());
        if (players.Count == 0)
        {
            args.Player.SendErrorMessage("Jugador no encontrado.");
            return;
        }
        if (players.Count > 1)
        {
            args.Player.SendMultipleMatchError(players.Select(p => p.Name));
            return;
        }

        SpawnModifiedItem(args.Player, players.First(), args.Parameters, 1);
    }

    private void SpawnModifiedItem(TSPlayer sender, TSPlayer target, List<string> parameters, int itemIndex)
    {
        var items = TShock.Utils.GetItemByIdOrName(parameters[itemIndex]);
        if (items.Count == 0)
        {
            sender.SendErrorMessage("No se encontro ese objeto.");
            return;
        }
        if (items.Count > 1)
        {
            sender.SendMultipleMatchError(items.Select(i => $"{i.Name} ({i.type})"));
            return;
        }

        Item baseItem = items.First();
        int stack = 1;

        for (int i = itemIndex + 1; i < parameters.Count - 1; i += 2)
        {
            string key = parameters[i].ToLower();
            if ((key == "cantidad" || key == "st") && int.TryParse(parameters[i + 1], out int st))
                stack = Math.Clamp(st, 1, baseItem.maxStack);
        }

        int idx = Item.NewItem(new EntitySource_DebugCommand(), (int)target.X, (int)target.Y, baseItem.width, baseItem.height, baseItem.type, stack, true, 0);
        Item item = Main.item[idx].inner;

        for (int i = itemIndex + 1; i < parameters.Count - 1; i += 2)
        {
            string key = parameters[i].ToLower();
            string val = parameters[i + 1];

            switch (key)
            {
                case "daño":
                case "dano":
                case "d":
                    if (int.TryParse(val, out int d)) item.damage = d;
                    break;
                case "tamaño":
                case "tamano":
                case "sc":
                    if (float.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out float sc)) item.scale = sc;
                    break;
                case "velocidad":
                case "vel":
                case "ut":
                    if (int.TryParse(val, out int ut))
                    {
                        item.useTime = ut;
                        item.useAnimation = ut;
                    }
                    break;
                case "proyectil":
                case "s":
                    if (int.TryParse(val, out int s))
                    {
                        item.shoot = s;
                        if (item.shootSpeed <= 0) item.shootSpeed = 12f;
                    }
                    break;
                case "velproyectil":
                case "ss":
                    if (float.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out float ss)) item.shootSpeed = ss;
                    break;
                case "empuje":
                case "kb":
                    if (float.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out float kb)) item.knockBack = kb;
                    break;
                case "color":
                case "hc":
                    if (uint.TryParse(val.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint hex))
                    {
                        item.color = new Color((byte)((hex >> 16) & 0xFF), (byte)((hex >> 8) & 0xFF), (byte)(hex & 0xFF));
                    }
                    break;
            }
        }

        NetMessage.SendData((int)PacketTypes.UpdateItemDrop, -1, -1, null, idx);
        NetMessage.SendData((int)PacketTypes.TweakItem, -1, -1, null, idx, 255, 63);

        sender.SendSuccessMessage($"Se entrego {item.Name} modificado a {target.Name}.");
    }
}

