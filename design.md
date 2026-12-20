
# DESIGN.md

## Design Vision

Elevate the existing website into a distinctive,
premium, art-directed digital experience.

Preserve the current premium aesthetic, brand
identity, recognizable colors and overall mood.

The website must no longer feel like a generic
AI-generated template.

Design direction:

- Premium editorial design
- Creative digital art direction
- Apple-inspired usability and visual clarity
- Distinctive, recognizable brand identity
- Award-quality web design

## Design References

Creative direction:
https://www.awwwards.com/sites/no-mercy-michel

Usability and interaction principles:
https://developer.apple.com/design/human-interface-guidelines/

Review all images in /design-references.

Extract design principles, creative confidence,
composition, typography and interaction ideas.

Do not reproduce the reference websites,
their branding, layouts or proprietary assets.

## Preserve Existing Identity

Before redesigning, identify what already makes
the existing website feel premium.

Preserve its strongest qualities.

Do not replace the entire brand identity.
Do not randomly change the color palette.
Do not introduce a generic new visual theme.

Every design decision must feel like a natural
evolution of the existing website.

## Anti-AI Design Rules

Avoid visual patterns commonly associated with
generic AI-generated websites:

- Repetitive three-column feature grids
- Excessive cards and containers
- Random purple and blue gradients
- Excessive glassmorphism
- Glowing borders everywhere
- Unnecessary pill-shaped badges
- Generic marketing phrases
- Identical section layouts
- Meaningless decorative elements
- Excessive rounded rectangles
- Unnecessary icons
- Placeholder illustrations
- Fake statistics and testimonials

Do not make every section look like a component
from the same generic UI template.

## Art Direction

Create a recognizable visual signature unique
to this website.

Use intentional composition, expressive
typography, strong imagery and visual rhythm.

Experiment with:

- Editorial layouts
- Controlled asymmetry
- Layered visual elements
- Distinctive typography
- Full-width visual compositions
- Creative section transitions
- Intentional negative space
- Custom brand-specific details

Do not apply these techniques everywhere.
Choose the techniques that fit the content.

Creativity must never compromise usability.

## Apple-Inspired Design Principles

Apply Apple's Human Interface Guidelines
as inspiration, adapted for the web.

Prioritize:

- Clarity
- Consistency
- Legibility
- Intuitive interaction
- Accessibility
- Visual hierarchy
- Content-first layouts
- Progressive disclosure
- Familiar navigation behavior

Make interactive elements clearly recognizable.

Use consistent interaction states and
predictable navigation.

Keep the interface calm and structured,
even when the visual presentation is creative.

Do not imitate Apple's exact interfaces or
force Liquid Glass onto the website.

## Typography

Treat typography as a primary design element.

Use expressive headings with a clear hierarchy.
Maintain readable body text and line lengths.

Use a maximum of two complementary typefaces.

Use fluid responsive typography where appropriate.
Avoid excessively large headings on mobile.

Typography should feel intentional and
specific to the existing brand.

## Color System

Preserve the existing brand palette.

Refine the colors into a consistent token system:

- Background
- Surface
- Elevated surface
- Primary text
- Secondary text
- Border
- Brand accent
- Focus
- Success
- Warning
- Error

Use gradients only when they have a clear
visual purpose.

Ensure accessible contrast.

## Motion Design

Animations should feel smooth, natural,
purposeful and premium.

Use motion to communicate relationships,
provide feedback and enhance storytelling.

Avoid:

- Constant distracting animations
- Scroll hijacking
- Excessive parallax
- Slow blocking transitions
- Gratuitous mouse-follow effects

Respect prefers-reduced-motion.

Never make essential content dependent on
animation, hover or WebGL.

## Mobile-First Experience

Mobile is equally important as desktop.

Never treat mobile as a scaled-down version
of the desktop composition.

Design deliberate mobile layouts with:

- Clear navigation
- Comfortable reading sizes
- Logical section ordering
- Accessible controls
- Appropriate spacing
- Simple interaction patterns
- Well-positioned primary actions

Aim for touch targets of at least 44x44 CSS px.

Respect mobile safe areas where applicable.

Avoid horizontal page scrolling.
Avoid hover-only functionality.
Avoid overlapping or truncated content.
Avoid content hidden merely to simplify layout.

Ensure the website works smoothly even
on less powerful mobile devices.

## Responsive Testing

Test the rendered website at these widths:

- 320px
- 375px
- 390px
- 430px
- 768px
- 1024px
- 1440px
- 1920px

Check mobile portrait and landscape,
desktop and tablet layouts.

Verify navigation, buttons, forms,
scrolling and interaction states.

## Accessibility

Target WCAG 2.2 AA.

Ensure:

- Appropriate color contrast
- Semantic HTML
- Visible keyboard focus
- Accessible navigation
- Descriptive control labels
- Reduced-motion support
- Text resizing without broken layouts

## Performance

Keep the website lightweight and responsive.

Optimize images and fonts.
Avoid unnecessary JavaScript dependencies.

Do not introduce heavy 3D libraries unless
they have a meaningful design purpose and
their use has been approved.

Prioritize real-world mobile performance.

## Technical Constraints

This is a visual redesign only.

Preserve:

- Existing technology stack
- Backend logic
- Authentication
- API contracts
- Database
- Routes
- Existing features
- Form behavior
- Existing business logic
- SEO metadata
- Existing content

Presentation markup and styles may be
improved without changing functionality.

## Quality Assurance

Use available Playwright browser tooling
to inspect the actual rendered website.

Capture before-and-after screenshots.

Perform at least two visual refinement passes.

Do not declare the redesign complete without
reviewing both desktop and mobile layouts,
or reporting any unavailable browser tooling.

Run existing build and regression checks.
