# Open For Business for The Sims 3

A port of *The Sims 2: Open for Business* to The Sims 3. Your Sims can own and run shops, clothing stores, restaurants, salons, ticketed venues and factories, at home or on community lots. It uses the original TS2 objects, animations and rules, adapted to the TS3 open world and interface.

Current version: **0.40.19**. Get it from the [latest release](https://github.com/ElanVR/Sims-3-Open-For-Business/releases/latest).

> [!WARNING]
> **This mod is in beta.** Expect bugs and unfinished details, and expect some systems to change between versions.
>
> **Start a new save to use it.** An existing save, especially a long or heavily modded one, is more likely to have problems. If you use one anyway, make a copy first and play on the copy.

## Contents

- [Installation](#installation)
- [Creating a business](#creating-a-business)
- [Types of business](#types-of-business)
- [Business hours](#business-hours)
- [Employees and managers](#employees-and-managers)
- [Factories](#factories)
- [Servos](#servos)
- [Community businesses](#community-businesses)
- [Updating and uninstalling](#updating-and-uninstalling)
- [Reporting a problem](#reporting-a-problem)
- [Development](#development)

## Installation

1. Close the game.
2. Download `Elanvr_OpenForBusiness_TS3.package` from the [latest release](https://github.com/ElanVR/Sims-3-Open-For-Business/releases/latest).
3. Put it in `Documents/Electronic Arts/The Sims 3/Mods/Packages`. If you have an older version, replace it: there must be only one copy.
4. Start the game and create a **new save**.

**Requirements**

- The mod is built and tested on The Sims 3 version 1.67. Other versions are untested.
- Your `Mods` folder must already be set up to load packages.
- Pet shops need the *Pets* expansion.

The mod's texts are available in the 23 languages of The Sims 3. This guide uses the English names.

## Creating a business

The owner must be a young adult or older, and their household must own the lot. At home, a teen can own a business too.

### 1. Register the lot

| Where | How |
|---|---|
| **At home** | On a phone or computer on your home lot, choose **Business… > Start Home Business**. On a cell phone, the menu is under **Smartphone…**. |
| **On a community lot** | Buy the lot through the game's real estate system, with full ownership. Then use a computer: **Real Estate > Start a Business on an Owned Community Lot**. |

You do not choose a type of business. The mod detects what the lot offers from the objects you place on it.

The business usually opens as soon as you register it. If you are not ready, close it with an open/closed sign while you set up.

### 2. Set up the lot

1. In Buy Mode, place the objects for the services you want (see [Types of business](#types-of-business)). The catalog has a filter for the mod's objects.
2. Place an **open/closed sign** on a wall. It opens and closes the business, calls in employees and sends them home.
3. If you sell merchandise, click each item and choose **Put Up for Sale**. Prices start at 15% above wholesale cost. You can change the price of one item, or of everything from the cash register.
   Produce stands, freezers and shop refrigerators have an inventory instead: fill it with **View Contents** or **Stock Ingredients...**, then choose **Put Contents Up for Sale**.

### 3. Hire and assign employees

1. On the phone or computer, choose **Business… > Hire Employees For This Lot**.
2. Click the object where each one should work (register, stove, podium, salon chair, workstation…) and choose its **Assign** option.

Your own Sims can do the work too, so a small business can start without employees.

### 4. Open

Use **Open Business** on the sign, or set the [business hours](#business-hours) and let it open by itself.

A teen or older from the owner's household must be on the lot while the business is open. If nobody is there, the business closes, unless it has a [manager](#managers).

> [!CAUTION]
> The sign's **Close Business** only closes for the day. **Business… > Close Business** on the phone or computer shuts down a home business *permanently*. The lot and its objects are kept.

## Types of business

A lot has one business, but that business can combine any of these services. Customers can move from one to another during the same visit. Each service only needs its own equipment, so an incomplete restaurant does not stop the shop from selling.

| Service | What it needs | Who works there |
|---|---|---|
| **Shop** | Items put up for sale, and the mod's cash register on a counter | Cashier, sales, restocking |
| **Clothing store** | Clothing racks, a cash register and fitting booths for trying clothes on | Cashier, sales, restocking |
| **Pet shop** | Pet displays and a cash register (*Pets* expansion) | Cashier, sales, restocking |
| **Restaurant** | Host podium, the mod's restaurant stove, tables with chairs (or bars with stools), and at least one dish on the menu | Host, chef, server |
| **Salon** | Ug-No-More Makeover Station | Stylist |
| **Ticketed venue** | An hourly admission fee | Nobody |
| **Massages** | Soft'n'Tender Massage Table | Massage therapist |
| **Lemonade** | "Squeezin' It" Lemonade Stand | Lemonade seller |
| **Bar, coffee bar and DJ** | A bar, coffee bar or DJ booth from The Sims 3 | Bartender, barista, DJ |

### Shops

- Customers browse, decide what they want and pay at the register. Sales socials help them decide.
- When an item sells, a sign takes its place. Restocking costs the wholesale price, and an employee assigned to **Restocking** can do it. Ingredients are restocked with identical ones you already have first, at no cost. Seeds and other harvestables are never bought, so keep some in reserve.
- Almost any catalog object can be sold, including cars on the turntable display. Pets and clothes use their own displays and racks.

### Restaurants

- The host seats each group, the server takes the order, the chef cooks it, and the group pays at the end.
- Choose the dishes with **Plan Menu**. Menu prices are separate from shop prices.
- Your Sims can eat there too. Ask for a table at the podium.

### Salons

- Customers sit in the chair and pay for a makeover. The stylist's Cosmetology badge matters.

### Ticketed venues

- Visitors pay for each hour they stay. This suits gyms, pools, clubs, arcades or museums.
- Turn it on with the **Electron-Ticket** machine, or in the business settings with **Enable Paid Admission**, and set the hourly fee.
- The owner's household and employees never pay.

### Customer loyalty, rank and perks

Good service earns loyalty stars, and stars raise the business rank. Each new rank gives perk points for business perks, such as cash grants, wholesale discounts and stronger sales techniques.

## Business hours

Choose **Business… > Business Hours** on the phone or computer. In Edit Town, select the lot and use the stopwatch button.

- **Each day has its own hours**, in 30-minute steps. Click a day to make it a day off.
- **The copy button** on a row applies those hours to every other working day.
- **Closing earlier than opening** means the shift ends the next day. For example, 20:00 to 02:00.
- **The same opening and closing time** means open 24 hours.
- **Open and close automatically on this schedule** must be ticked for the hours to apply. Without it, they are only saved.

With automatic opening on:

1. **30 minutes before opening**, employees are called in. They are paid from when they arrive.
2. **At opening time**, the business opens, as long as someone from the household is there or it has a manager. If not, it opens when one of them arrives.
3. **At closing time**, it closes to new customers. Employees finish the sales and meals in progress, then go home.

You can still use the sign. If you close by hand during a shift, the business stays closed until the next shift. If you open outside the schedule, it does not close by itself.

## Employees and managers

- **Wages** are hourly. Paying below the fair wage makes employees unhappy, and they can quit.
- **One employee, one post.** Assigning someone to a new object frees them from the previous one.
- **There is no limit** on the number of employees.
- **Cleaning** covers dirty dishes, puddles and dirty objects, and also repairs what breaks.
- **To let someone go,** choose **Lay Off Employee** to part on good terms. Firing them costs you their loyalty as a customer.
- **Uniforms** can be created and assigned from the employee's options.
- **Talent badges** (bronze, silver, gold) improve with practice: Sales, Cash Register, Restocking, Cosmetology, Flower Arranging, Toy Making and Robotery.

### Managers

A manager keeps the business running while the household is away. You can promote an employee when both are true:

- The business is on a **community lot**. Home businesses cannot have managers.
- The employee has **five badge levels** in total. Bronze counts as one, silver as two and gold as three.

You can check on the business by phone with **Check In with Manager**.

## Factories

A factory is a business where Sims craft products at workstations. You can sell them in your own shop or cash them in directly. There are three workstations: **toys**, **flowers** and **robots**.

### How to run one

1. Place a workstation on the lot. On a registered business, the business household pays for the materials. Anywhere else, the crafter's household does.
2. Click it and choose **Make One…** or **Make Many…**. You can choose the design, name and description of each product.
3. To put an employee on it, use **Assign Toy Maker**, **Assign Florist** or **Assign Robotics Maker**, then choose the product. They make that product over and over while the business is open.
4. Finished products go to the business owner's inventory. If you make just one, it stays on the workstation, where you can store it or sell it for its base value (half if it is defective).
5. To sell them in the shop, put them on display and choose **Put Up for Sale**. Crafted items are restocked with matching items you have already made, so keep some in reserve.

An interrupted product keeps its progress and materials, and can be resumed.

### Products

A crafter must be a teen or older. Better badges unlock more products and make the work faster. Some products can come out defective; a better badge usually lowers that risk, and a good mood helps.

| Badge needed | Toys | Flowers | Robots |
|---|---|---|---|
| **None** | Sir Bricks-a-Lot (§32 → §35) | Daisies (§36 → §40) | Toy Robot (§108 → §120) |
| **Bronze** | Clown-In-A-Box (§75 → §85), Fire Truck (§43 → §50) | Wildflowers (§47 → §55), Tulips (§61 → §70) | HydroBot (§320 → §400), CleanBot (§560 → §800) |
| **Silver** | Twirl, Spin and Wobble! (§260 → §300), Kite (§60 → §90) | Mixed bouquet (§68 → §85), Roses (§96 → §120) | SentryBot (§720 → §1,200), MunchieBot (§1,200 → §2,000) |
| **Gold** | Water Wiggler (§400 → §450) | Snapdragons (§240 → §300) | Servo (§3,000 → §6,000) |

*Cost of materials → base value, before your shop's markup.*

### What the robots do

| Robot | Job |
|---|---|
| **HydroBot** | Waters plants and puts out fires |
| **CleanBot** | Cleans up trash, ashes, old newspapers and dirty dishes |
| **SentryBot** | Protects the lot from intruders |
| **MunchieBot** | Fetches food for hungry Sims (§40 per delivery) |
| **Servo** | A humanoid robot that joins your household |

The first four can be turned on and off. They can break down or go haywire, and then need repairs.

## Servos

A Servo is a playable robot Sim with its own needs, skills and relationships.

### Getting one

1. Craft a Servo at the robot workstation, which needs a **gold robotics badge** and §3,000. It takes about half a Sim day of work.
2. Click the inactive Servo, choose **Initialize As… > Male** or **Female**, and give it a name. A teen or older must do it.

The Servo joins the household of the Sim who activates it, so there must be room for one more. It cannot be activated in the university world.

It copies the **traits, lifetime wish and skills** of the Sim who activates it, and starts with Cooking and Handiness at maximum. Servos do not age.

### Needs

A Servo has four needs:

- **Power:** a full battery lasts a little over a day. Use **Recharge** before it runs out. The Servo goes outdoors to do it, so it needs a clear way out, and a full recharge takes a little over two hours. It also goes by itself when the battery is very low. If it reaches zero, it shuts down and another Sim has to choose **Power Up**.
- **Fun** and **Social:** they work as for any Sim.
- **Environment:** good decoration raises it, and dirt lowers it.

It does not need to eat, sleep, shower or use the toilet.

### Chores

With **Do Chores** on, a Servo at home looks for something to do every hour: caring for babies and toddlers, repairs, cleaning and gardening. It only does this when it is free, and it respects the game's free will setting.

### Things to watch

- **Keep it happy.** In a bad mood, a Servo can run amok and then break down. Another Sim has to repair it. The higher their Handiness, the faster the repair and the lower the risk of a shock.
- **Keep it dry.** Swimming, bathing, showering or splashing drains its battery very quickly.

## Community businesses

Community lots that nobody owns can also have working businesses. Place the mod's equipment on one in Edit Town: stocked shop displays or clothing racks, a podium with a restaurant stove, or salon chairs. The mod registers the lot and creates its staff, with uniforms.

These businesses are open 24 hours by default. To change that, select the lot in Edit Town and use the stopwatch button.

## Updating and uninstalling

**To update,** close the game and replace the old `.package` with the new one. Keep a copy of your save.

**To uninstall,** do not just delete the file, because your save contains objects from the mod:

1. In the game, click a lot and open **Manage Businesses**. Choose **Prepare to Uninstall**: from the list or, if the lot already has a business, from its settings.
2. If you used the mod in travel worlds, prepare each of those worlds first.
3. Save in a **new slot**, exit the game and remove the package.

This closes the businesses and removes the mod's objects. Servos become ordinary Sims and keep their name, skills and relationships.

## Reporting a problem

Open an [issue](https://github.com/ElanVR/Sims-3-Open-For-Business/issues) with:

- The mod version, and whether it happened in a new or an existing save.
- What you were doing, what you expected and what happened.
- The type of lot, the employees involved and any other mods you use.
- A screenshot or video, if you can.

To record a diagnostic log, open the cheat console and enter `ofbdebug on`. Repeat the problem, then enter `ofbdebug off`.

## Development

Most of the internal documentation is in Spanish.

| Folder | Contents |
|---|---|
| `modules/` | Game logic and objects, by type of business |
| `ui/` | Windows, layouts and textures |
| `resources/` | Generated resources and translations |
| `tools/` | Build, packaging and verification scripts |
| `tests/`, `automation/` | Regression suites and the in-game test bench |
| `docs/` | Guides, version notes and research |

- [Object index](docs/OBJECT_INDEX.md), [modules](modules/README.md), [interfaces](ui/README.md) and [project structure](docs/PROJECT_STRUCTURE.md)
- [Setting up a clone](README_GITHUB.md): the game's own libraries and the original EA files are not in this repository, and you need them to compile

```powershell
python project.py check
python project.py compile
python project.py test --suite all
```

## Credits

*The Sims*, *The Sims 2: Open for Business* and *The Sims 3* are trademarks of Electronic Arts. This is an unofficial fan project, not affiliated with or endorsed by EA.

The original objects, animations, textures, texts and game code belong to **Electronic Arts / Maxis**.

This project would not exist without the work of the Sims modding community.

**Code included in this repository.** These files keep their own licenses and copyright notices:

| Project | Authors | License | Where |
|---|---|---|---|
| [s3pi](https://github.com/marcos4503/sims3-package-interface) (Sims 3 Package Interface) | Peter L Jones | GPL-3.0 | `research/` |
| [s3py](https://github.com/garthand/s3py) | garthand | GPL-3.0 | `research/animations/vendor/` ([license](research/animations/vendor/LICENSE)) |
| [SimPE](https://github.com/simtactics/SimPE) and [PJSE](https://github.com/frankwilco/PJSE) | Ambertation, Peter L Jones, GramzeSweatShop and contributors | GPL-2.0 or later, as stated in the files | `research/` |
| [OpenTS2](https://github.com/LazyDuchess/OpenTS2) | LazyDuchess and contributors | MPL-2.0 | `research/animations/` |

**Ideas and behavior**

- **simler90**, for the *Massage Business Mod* for The Sims 2. The massage business follows its rules.
- **A friend of the author**, whose robot mod inspired the MunchieBot's restaurant trips and the way robots choose where to go.

**Tools and references**

- [io_ts2_gmdc](https://github.com/djalex88/io_ts2_gmdc) by djalex88, for reading The Sims 2 models.
- [opensims2](https://github.com/opensims2/opensims2-public), for checking The Sims 2 animation format.
- [NRaas](https://github.com/Chain-Reaction/NRaas), by Twallan, Chain Reaction and contributors, for its public source code and the ErrorTrap logs.
- [Mod The Sims](https://modthesims.info), for its wiki and tutorials on the game's file formats.
- [ILSpy](https://github.com/icsharpcode/ILSpy), [NumPy](https://numpy.org), [Pillow](https://python-pillow.org) and [FFmpeg](https://ffmpeg.org).

If your work is used here and is missing or credited incorrectly, please open an [issue](https://github.com/ElanVR/Sims-3-Open-For-Business/issues).
